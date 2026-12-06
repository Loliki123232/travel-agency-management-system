using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Services.Interfaces;

public interface ITransportPricingService
{
    decimal Calculate(
        TransportType transportType,
        double distanceKm);
}