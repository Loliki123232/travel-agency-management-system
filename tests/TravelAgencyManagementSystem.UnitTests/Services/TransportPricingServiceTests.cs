using TravelAgencyManagementSystem.Domain.Enums;
using TravelAgencyManagementSystem.Services.Services;
using Xunit;

namespace TravelAgencyManagementSystem.UnitTests.Services;

public class TransportPricingServiceTests
{
    private readonly TransportPricingService _service = new();

    [Theory]
    [InlineData(TransportType.Plane, 2000, 12000)]
    [InlineData(TransportType.Plane, 2001, 9004.5)]
    [InlineData(TransportType.Train, 2000, 5000)]
    [InlineData(TransportType.Train, 2001, 3001.5)]
    [InlineData(TransportType.Bus, 3000, 12000)]
    [InlineData(TransportType.Bus, 3001, 12004)]
    [InlineData(TransportType.Ship, 2000, 8000)]
    [InlineData(TransportType.Ship, 2001, 7003.5)]
    public void Calculate_ReturnsExpectedPrice(
        TransportType transportType,
        double distanceKm,
        double expectedPrice)
    {
        // Act
        decimal result = _service.Calculate(transportType, distanceKm);

        // Assert
        Assert.Equal(Convert.ToDecimal(expectedPrice), result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void Calculate_ThrowsException_WhenDistanceIsNotPositive(
        double distanceKm)
    {
        // Act
        Action act = () => _service.Calculate(
            TransportType.Plane,
            distanceKm);

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    [Fact]
    public void Calculate_ThrowsException_WhenTransportTypeIsUnknown()
    {
        // Act
        Action act = () => _service.Calculate(
            (TransportType)999,
            1000);

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }
}