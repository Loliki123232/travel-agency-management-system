using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Services.Interfaces;

namespace TravelAgencyManagementSystem.Services.Services;

public class HotelPricingService : IHotelPricingService
{
    public decimal CalculateTotal(
        Hotel hotel,
        int nights,
        IEnumerable<HotelService> selectedServices)
    {
        ArgumentNullException.ThrowIfNull(hotel);
        ArgumentNullException.ThrowIfNull(selectedServices);

        if (nights <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(nights),
                "Количество ночей должно быть больше нуля.");
        }

        decimal accommodationPrice =
            hotel.BasePricePerNight * nights;

        decimal additionalServicesPrice =
            selectedServices.Sum(service => service.CalculatePrice(nights));

        return accommodationPrice + additionalServicesPrice;
    }
}