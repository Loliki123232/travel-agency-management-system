using TravelAgencyManagementSystem.Domain.Entities;

namespace TravelAgencyManagementSystem.Services.Interfaces;

public interface IHotelPricingService
{
    decimal CalculateTotal(
        Hotel hotel,
        int nights,
        IEnumerable<HotelService> selectedServices);
}