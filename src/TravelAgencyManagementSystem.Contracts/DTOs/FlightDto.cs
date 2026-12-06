namespace TravelAgencyManagementSystem.Contracts.DTOs;

public record FlightDto(
    Guid Id,
    string TransportType,
    string FromCity,
    string ToCity,
    decimal Price,
    DateTime DepartureTime
);