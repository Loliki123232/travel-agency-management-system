namespace TravelAgencyManagementSystem.Contracts.DTOs;

public record UpdateHotelRequest(
    Guid Id,
    string Name,
    int Stars,
    decimal BasePricePerNight
);