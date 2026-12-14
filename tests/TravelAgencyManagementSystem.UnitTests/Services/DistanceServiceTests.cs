
using System.Net;
using System.Text;
using TravelAgencyManagementSystem.Contracts.DTOs;
using TravelAgencyManagementSystem.Infrastructure.Services;
using Xunit;

namespace TravelAgencyManagementSystem.UnitTests.Services;

public class DistanceServiceTests
{
    [Fact]
    public async Task GetDistanceKmAsync_EmptyCity_ReturnsInvalidCity()
    {
        // Arrange
        var factory = new FakeHttpClientFactory((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));

        var service = new DistanceService(factory);

        var request = new CalculateDistanceRequest("", "Paris");

        // Act
        var result = await service.GetDistanceKmAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("INVALID_CITY", result.ErrorCode);
        Assert.Null(result.DistanceKm);
        Assert.Empty(factory.Requests);
    }

    [Fact]
    public async Task GetDistanceKmAsync_SameCities_ReturnsSameCity()
    {
        // Arrange
        var factory = new FakeHttpClientFactory((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));

        var service = new DistanceService(factory);

        var request = new CalculateDistanceRequest("Berlin", " berlin ");

        // Act
        var result = await service.GetDistanceKmAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("SAME_CITY", result.ErrorCode);
        Assert.Empty(factory.Requests);
    }

    [Fact]
    public async Task GetDistanceKmAsync_UnknownOrigin_ReturnsFromCityNotFound()
    {
        // Arrange
        var factory = new FakeHttpClientFactory((uri, _) =>
        {
            if (uri.Host == "nominatim.openstreetmap.org")
            {
                return Task.FromResult(JsonResponse("[]"));
            }

            throw new InvalidOperationException("Unexpected HTTP request.");
        });

        var service = new DistanceService(factory);

        var request = new CalculateDistanceRequest("UnknownCity", "Paris");

        // Act
        var result = await service.GetDistanceKmAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("FROM_CITY_NOT_FOUND", result.ErrorCode);
        Assert.Null(result.DistanceKm);
        Assert.Single(factory.Requests);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GetDistanceKmAsync_ValidCities_ReturnsSelectedDistance(bool useRoadNetwork)
    {
        // Arrange
        var factory = new FakeHttpClientFactory((uri, _) =>
        {
            if (uri.Host == "nominatim.openstreetmap.org")
            {
                var city = GetQueryParameter(uri, "q");

                var json = city switch
                {
                    "Berlin" => """
                        [
                            {
                                "lat": "52.5200",
                                "lon": "13.4050"
                            }
                        ]
                        """,

                    "Paris" => """
                        [
                            {
                                "lat": "48.8566",
                                "lon": "2.3522"
                            }
                        ]
                        """,

                    _ => "[]"
                };

                return Task.FromResult(JsonResponse(json));
            }

            if (uri.Host == "router.project-osrm.org")
            {
                const string routeJson = """
                    {
                        "code": "Ok",
                        "routes": [
                            {
                                "distance": 1050500
                            }
                        ]
                    }
                    """;

                return Task.FromResult(JsonResponse(routeJson));
            }

            throw new InvalidOperationException("Unexpected HTTP request.");
        });

        var service = new DistanceService(factory);

        var request = new CalculateDistanceRequest("Berlin", "Paris", useRoadNetwork);

        // Act
        var result = await service.GetDistanceKmAsync(request);

        // Assert
        Assert.True(result.Success);
        Assert.Null(result.ErrorCode);
        if (useRoadNetwork)
        {
            Assert.Equal(1050.5, result.DistanceKm);
            Assert.Equal(3, factory.Requests.Count);
            Assert.Contains(factory.Requests, request => request.UserAgent.Contains("TravelAgencyManagementSystem/1.0"));
        }
        else
        {
            Assert.InRange(result.DistanceKm!.Value, 870, 885);
            Assert.Equal(2, factory.Requests.Count);
        }
        var previousCalls = factory.Requests.Count;
        var repeated = await service.GetDistanceKmAsync(new CalculateDistanceRequest(" berlin ", "PARIS", useRoadNetwork));
        Assert.Equal(result, repeated);
        Assert.Equal(previousCalls, factory.Requests.Count);
    }

    [Theory]
    [InlineData("invalid", "INVALID_EXTERNAL_RESPONSE")]
    [InlineData("unavailable", "EXTERNAL_SERVICE_UNAVAILABLE")]
    [InlineData("timeout", "REQUEST_TIMEOUT")]
    public async Task Classification_DoesNotCacheTransientFailure(string mode, string expected)
    {
        var factory = new FakeHttpClientFactory((_, _) => mode switch
        {
            "invalid" => Task.FromResult(JsonResponse("[{\"lat\":\"broken\"}]")),
            "unavailable" => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)),
            _ => Task.FromException<HttpResponseMessage>(new TaskCanceledException())
        });
        var service = new DistanceService(factory);
        var request = new CalculateDistanceRequest("Berlin", "Paris");
        Assert.Equal(expected, (await service.GetDistanceKmAsync(request)).ErrorCode);
        Assert.Equal(expected, (await service.GetDistanceKmAsync(request)).ErrorCode);
        Assert.Equal(2, factory.Requests.Count);
    }

    private static HttpResponseMessage JsonResponse(string json)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json")
        };
    }

    private static string GetQueryParameter(Uri uri, string parameterName)
    {
        var query = uri.Query.TrimStart('?');

        var parameter = query
            .Split('&')
            .FirstOrDefault(part =>
                part.StartsWith(parameterName + "=", StringComparison.Ordinal));

        if (parameter is null)
            return string.Empty;

        return Uri.UnescapeDataString(
            parameter[(parameterName.Length + 1)..]);
    }

    private sealed class FakeHttpClientFactory : IHttpClientFactory
    {
        private readonly Func<Uri, CancellationToken, Task<HttpResponseMessage>>
            _responseFactory;

        public List<(string Url, string UserAgent)> Requests { get; } = [];

        public FakeHttpClientFactory(
            Func<Uri, CancellationToken, Task<HttpResponseMessage>> responseFactory)
        {
            _responseFactory = responseFactory;
        }

        public HttpClient CreateClient(string name)
        {
            var handler = new FakeHttpMessageHandler(
                _responseFactory,
                Requests);

            return new HttpClient(handler);
        }
    }

    private sealed class FakeHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<Uri, CancellationToken, Task<HttpResponseMessage>>
            _responseFactory;

        private readonly List<(string Url, string UserAgent)> _requests;

        public FakeHttpMessageHandler(
            Func<Uri, CancellationToken, Task<HttpResponseMessage>> responseFactory,
            List<(string Url, string UserAgent)> requests)
        {
            _responseFactory = responseFactory;
            _requests = requests;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var uri = request.RequestUri
                ?? throw new InvalidOperationException("Request URI is missing.");

            var userAgent = request.Headers.UserAgent.ToString();

            _requests.Add((uri.ToString(), userAgent));

            return await _responseFactory(uri, cancellationToken);
        }
    }
}
