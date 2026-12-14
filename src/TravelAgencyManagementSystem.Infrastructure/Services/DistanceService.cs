using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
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

    private readonly ILogger<DistanceService>? _logger;
    private readonly ConcurrentDictionary<string, CacheEntry<(double Latitude, double Longitude)>> _coordinates = new();
    private readonly ConcurrentDictionary<(string From, string To, bool Road), CacheEntry<CalculateDistanceResult>> _distances = new();

    public DistanceService(IHttpClientFactory httpClientFactory, ILogger<DistanceService>? logger = null)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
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

        var key = (request.FromCity.Trim().ToUpperInvariant(), request.ToCity.Trim().ToUpperInvariant(), request.UseRoadNetwork);
        if (TryRead(_distances, key, out var cached))
            return cached;

        try
        {
            var fromCoordinates = await GetCoordinatesAsync(
                request.FromCity.Trim(),
                cancellationToken);

            if (fromCoordinates is null)
            {
                return Failure("FROM_CITY_NOT_FOUND");
            }

            var toCoordinates = await GetCoordinatesAsync(
                request.ToCity.Trim(),
                cancellationToken);

            if (toCoordinates is null)
            {
                return Failure("TO_CITY_NOT_FOUND");
            }

            var result = request.UseRoadNetwork
                ? await GetRouteDistanceAsync(fromCoordinates.Value, toCoordinates.Value, cancellationToken)
                : new CalculateDistanceResult(true, DirectDistanceKm(fromCoordinates.Value, toCoordinates.Value), null);
            if (result.Success)
                Store(_distances, key, result);
            return result;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return ExternalFailure("REQUEST_TIMEOUT");
        }
        catch (HttpRequestException)
        {
            return ExternalFailure("EXTERNAL_SERVICE_UNAVAILABLE");
        }
        catch (JsonException)
        {
            return ExternalFailure("INVALID_EXTERNAL_RESPONSE");
        }
    }

    private async Task<(double Latitude, double Longitude)?> GetCoordinatesAsync(
        string city,
        CancellationToken cancellationToken)
    {
        var key = city.ToUpperInvariant();
        if (TryRead(_coordinates, key, out var cached))
            return cached;
        await GeocodingLock.WaitAsync(cancellationToken);

        try
        {
            if (TryRead(_coordinates, key, out cached))
                return cached;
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

            _lastGeocodingRequest = DateTimeOffset.UtcNow;
            using var response = await client.GetAsync(
                url,
                timeoutCts.Token);

            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(
                timeoutCts.Token);

            using var document = await JsonDocument.ParseAsync(
                stream,
                cancellationToken: timeoutCts.Token);

            var results = document.RootElement;

            if (results.ValueKind != JsonValueKind.Array)
                throw new JsonException();
            if (results.GetArrayLength() == 0)
                return null;

            var firstResult = results[0];
            if (firstResult.ValueKind != JsonValueKind.Object ||
                !TryCoordinate(firstResult, "lat", 90, out var latitude) ||
                !TryCoordinate(firstResult, "lon", 180, out var longitude))
                throw new JsonException();

            Store(_coordinates, key, (latitude, longitude));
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

        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("code", out var code) ||
            code.ValueKind != JsonValueKind.String)
            throw new JsonException();
        if (code.GetString() != "Ok")
            return Failure("ROUTE_NOT_FOUND");
        if (!root.TryGetProperty("routes", out var routes) || routes.ValueKind != JsonValueKind.Array)
            throw new JsonException();
        if (routes.GetArrayLength() == 0)
            return Failure("ROUTE_NOT_FOUND");
        if (routes[0].ValueKind != JsonValueKind.Object ||
            !routes[0].TryGetProperty("distance", out var distance) || distance.ValueKind != JsonValueKind.Number ||
            !distance.TryGetDouble(out var distanceMeters) || !double.IsFinite(distanceMeters) || distanceMeters <= 0)
            throw new JsonException();

        return new CalculateDistanceResult(
            Success: true,
            DistanceKm: distanceMeters / 1000.0,
            ErrorCode: null);
    }

    private static bool TryCoordinate(JsonElement item, string name, int maximum, out double value)
    {
        value = 0;
        return item.TryGetProperty(name, out var element) && element.ValueKind == JsonValueKind.String &&
            double.TryParse(element.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
            double.IsFinite(value) && Math.Abs(value) <= maximum;
    }

    private CalculateDistanceResult ExternalFailure(string code)
    {
        _logger?.LogWarning("Distance calculation failed: {ErrorCode}", code);
        return Failure(code);
    }

    private sealed record CacheEntry<T>(T Value, DateTimeOffset ExpiresAt);

    private static bool TryRead<TKey, T>(ConcurrentDictionary<TKey, CacheEntry<T>> cache, TKey key, out T value)
        where TKey : notnull
    {
        if (cache.TryGetValue(key, out var entry) && entry.ExpiresAt > DateTimeOffset.UtcNow)
        {
            value = entry.Value;
            return true;
        }

        value = default!;
        return false;
    }

    private static void Store<TKey, T>(ConcurrentDictionary<TKey, CacheEntry<T>> cache, TKey key, T value)
        where TKey : notnull
    {
        if (cache.Count >= 1024)
            cache.Clear();
        cache[key] = new CacheEntry<T>(value, DateTimeOffset.UtcNow.AddHours(24));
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
