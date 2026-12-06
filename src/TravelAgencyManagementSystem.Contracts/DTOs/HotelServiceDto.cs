namespace TravelAgencyManagementSystem.Contracts.DTOs;

public record HotelServiceDto(
    Guid Id,
    string Name,
    string Category,
    decimal Price
);