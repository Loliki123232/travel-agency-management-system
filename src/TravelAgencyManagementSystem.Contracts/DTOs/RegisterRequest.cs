namespace TravelAgencyManagementSystem.Contracts.DTOs;

public record RegisterRequest(
    string Email,
    string Password
);