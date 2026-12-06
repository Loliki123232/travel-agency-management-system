namespace TravelAgencyManagementSystem.Contracts.DTOs;

public record HotelDto(
    Guid Id,
    string Name,
    int Stars,
    decimal BasePricePerNight,
    IReadOnlyList<HotelServiceDto> Services
);