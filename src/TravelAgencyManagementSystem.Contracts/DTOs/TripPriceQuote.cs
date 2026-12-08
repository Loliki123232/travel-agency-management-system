namespace TravelAgencyManagementSystem.Contracts.DTOs;

public record TripPriceQuote(int Nights, decimal Transport, decimal Accommodation, decimal Services, bool IsTransportDistanceEstimated)
{
    public decimal Total => Transport + Accommodation + Services;
}
