namespace TravelAgencyManagementSystem.Contracts.DTOs;

public class CreateTripRequest
{
    public int ClientId { get; set; }
    public Guid FlightId { get; set; }
    public string TransportType { get; set; } = string.Empty;
    public string FromCity { get; set; } = string.Empty;
    public string ToCity { get; set; } = string.Empty;
    public DateTime DepartureDate { get; set; }
    public int Nights { get; set; }
    public Guid HotelId { get; set; }
    public IReadOnlyList<Guid> SelectedServiceIds { get; set; } = [];
}