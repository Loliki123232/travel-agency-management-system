using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Services.Interfaces;

public interface ITransportPricingService
{
    decimal CalculateAtRate(decimal pricePerKilometer, double distanceKm);

    decimal Calculate(
        TransportType transportType,
        double distanceKm);
}