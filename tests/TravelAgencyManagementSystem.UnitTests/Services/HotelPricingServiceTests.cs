using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;
using TravelAgencyManagementSystem.Services.Services;
using Xunit;

namespace TravelAgencyManagementSystem.UnitTests.Services;

public class HotelPricingServiceTests
{
    private readonly HotelPricingService _service = new();

    [Fact]
    public void CalculateTotal_ReturnsAccommodationAndServicesPrice()
    {
        // Arrange
        var hotel = new Hotel
        {
            BasePricePerNight = 5000
        };

        var selectedServices = new List<HotelService>
        {
            new() { Category = HotelServiceCategory.Meal, Price = 1000 },
            new() { Category = HotelServiceCategory.Excursion, Price = 1500 }
        };

        // Act
        decimal result = _service.CalculateTotal(
            hotel,
            5,
            selectedServices);

        // Assert
        Assert.Equal(31500m, result);
    }

    [Fact]
    public void CalculateTotal_ReturnsOnlyAccommodationPrice_WhenNoServicesSelected()
    {
        // Arrange
        var hotel = new Hotel
        {
            BasePricePerNight = 5000
        };

        // Act
        decimal result = _service.CalculateTotal(
            hotel,
            3,
            Enumerable.Empty<HotelService>());

        // Assert
        Assert.Equal(15000m, result);
    }

    [Fact]
    public void CalculateTotal_ThrowsException_WhenNightsAreNotPositive()
    {
        // Arrange
        var hotel = new Hotel
        {
            BasePricePerNight = 5000
        };

        // Act
        Action act = () => _service.CalculateTotal(
            hotel,
            0,
            Enumerable.Empty<HotelService>());

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    [Fact]
    public void CalculateTotal_ThrowsException_WhenHotelIsNull()
    {
        // Act
        Action act = () => _service.CalculateTotal(
            null!,
            3,
            Enumerable.Empty<HotelService>());

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }
}