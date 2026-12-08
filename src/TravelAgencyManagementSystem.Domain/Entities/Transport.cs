
using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Domain.Entities;

public class Transport
{
    public Guid Id { get; set; }

    public TransportType Type { get; set; }

    public string DepartureCity { get; set; } = string.Empty;

    public string ArrivalCity { get; set; } = string.Empty;

    public DateTime DepartureDate { get; set; }

    public DateTime ArrivalDate { get; set; }

    public decimal PricePerKilometer { get; set; }

    public double? RouteDistanceKm { get; set; }
}
