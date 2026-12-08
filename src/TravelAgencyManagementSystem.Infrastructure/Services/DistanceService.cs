
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using TravelAgencyManagementSystem.Contracts.DTOs;
using TravelAgencyManagementSystem.Services.Interfaces;

namespace TravelAgencyManagementSystem.Infrastructure.Services;

public class DistanceService : IDistanceService
{
    private const string GeocodingClientName = "Nominatim";
    private const string RoutingClientName = "OSRM";

    private static readonly SemaphoreSlim GeocodingLock = new(1, 1);
    private static DateTimeOffset _lastGeocodingRequest = DateTimeOffset.MinValue;

    private readonly IHttpClientFactory _httpClientFactory;

    public DistanceService(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<CalculateDistanceResult> GetDistanceKmAsync(
        CalculateDistanceRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.FromCity) ||
            string.IsNullOrWhiteSpace(request.ToCity))
        {
            return Failure("INVALID_CITY");
        }

        if (string.Equals(
            request.FromCity.Trim(),
            request.ToCity.Trim(),
            StringComparison.OrdinalIgnoreCase))
        {
            return Failure("SAME_CITY");
        }

        try
        {
            var fromCoordinates = await GetCoordinatesAsync(
                request.FromCity,
                cancellationToken);

            if (fromCoordinates is null)
            {
                return Failure("FROM_CITY_NOT_FOUND");
            }

            var toCoordinates = await GetCoordinatesAsync(
                request.ToCity,
                cancellationToken);

            if (toCoordinates is null)
            {
                return Failure("TO_CITY_NOT_FOUND");
            }

            if (!request.UseRoadNetwork)
                return new CalculateDistanceResult(true, DirectDistanceKm(fromCoordinates.Value, toCoordinates.Value), null);

            return await GetRouteDistanceAsync(
                fromCoordinates.Value,
                toCoordinates.Value,
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return Failure("REQUEST_TIMEOUT");
        }
        catch (HttpRequestException)
        {
            return Failure("EXTERNAL_SERVICE_UNAVAILABLE");
        }
        catch (JsonException)
        {
            return Failure("INVALID_EXTERNAL_RESPONSE");
        }
    }

    private async Task<(double Latitude, double Longitude)?> GetCoordinatesAsync(
        string city,
        CancellationToken cancellationToken)
    {
        await GeocodingLock.WaitAsync(cancellationToken);

        try
        {
            var elapsed = DateTimeOffset.UtcNow - _lastGeocodingRequest;
            var remainingDelay = TimeSpan.FromSeconds(1) - elapsed;

            if (remainingDelay > TimeSpan.Zero)
            {
                await Task.Delay(remainingDelay, cancellationToken);
            }

            var client = _httpClientFactory.CreateClient(GeocodingClientName);

            var url =
                "https://nominatim.openstreetmap.org/search" +
                $"?q={Uri.EscapeDataString(city)}" +
                "&format=json&limit=1";

            using var timeoutCts =
                CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            timeoutCts.CancelAfter(TimeSpan.FromSeconds(15));

            using var response = await client.GetAsync(
                url,
                timeoutCts.Token);

            _lastGeocodingRequest = DateTimeOffset.UtcNow;

            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(
                timeoutCts.Token);

            using var document = await JsonDocument.ParseAsync(
                stream,
                cancellationToken: timeoutCts.Token);

            var results = document.RootElement;

            if (results.ValueKind != JsonValueKind.Array ||
                results.GetArrayLength() == 0)
            {
                return null;
            }

            var firstResult = results[0];

            var latitude = double.Parse(
                firstResult.GetProperty("lat").GetString()!,
                CultureInfo.InvariantCulture);

            var longitude = double.Parse(
                firstResult.GetProperty("lon").GetString()!,
                CultureInfo.InvariantCulture);

            return (latitude, longitude);
        }
        finally
        {
            GeocodingLock.Release();
        }
    }

    private async Task<CalculateDistanceResult> GetRouteDistanceAsync(
        (double Latitude, double Longitude) from,
        (double Latitude, double Longitude) to,
        CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient(RoutingClientName);

        var url =
            "https://router.project-osrm.org/route/v1/driving/" +
            $"{from.Longitude.ToString(CultureInfo.InvariantCulture)}," +
            $"{from.Latitude.ToString(CultureInfo.InvariantCulture)};" +
            $"{to.Longitude.ToString(CultureInfo.InvariantCulture)}," +
            $"{to.Latitude.ToString(CultureInfo.InvariantCulture)}" +
            "?overview=false";

        using var timeoutCts =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        timeoutCts.CancelAfter(TimeSpan.FromSeconds(15));

        using var httpRequest = new HttpRequestMessage(
    HttpMethod.Get,
    url);

        httpRequest.Headers.UserAgent.ParseAdd(
            "TravelAgencyManagementSystem/1.0");

        using var response = await client.SendAsync(
            httpRequest,
            timeoutCts.Token);

        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(
            timeoutCts.Token);

        using var document = await JsonDocument.ParseAsync(
            stream,
            cancellationToken: timeoutCts.Token);

        var root = document.RootElement;

        if (!root.TryGetProperty("code", out var code) ||
            code.GetString() != "Ok")
        {
            return Failure("ROUTE_NOT_FOUND");
        }

        if (!root.TryGetProperty("routes", out var routes) ||
            routes.GetArrayLength() == 0)
        {
            return Failure("ROUTE_NOT_FOUND");
        }

        var distanceMeters = routes[0]
            .GetProperty("distance")
            .GetDouble();

        return new CalculateDistanceResult(
            Success: true,
            DistanceKm: distanceMeters / 1000.0,
            ErrorCode: null);
    }

    private static double DirectDistanceKm(
        (double Latitude, double Longitude) from, (double Latitude, double Longitude) to)
    {
        const double earthRadiusKm = 6371.0088;
        const double radians = Math.PI / 180;
        var latitude = Math.Sin((to.Latitude - from.Latitude) * radians / 2);
        var longitude = Math.Sin((to.Longitude - from.Longitude) * radians / 2);
        var haversine = latitude * latitude + Math.Cos(from.Latitude * radians) *
            Math.Cos(to.Latitude * radians) * longitude * longitude;
        return 2 * earthRadiusKm * Math.Asin(Math.Sqrt(Math.Clamp(haversine, 0, 1)));
    }

    private static CalculateDistanceResult Failure(string errorCode)
    {
        return new CalculateDistanceResult(
            Success: false,
            DistanceKm: null,
            ErrorCode: errorCode);
    }
}
