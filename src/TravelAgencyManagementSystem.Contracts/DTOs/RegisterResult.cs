namespace TravelAgencyManagementSystem.Contracts.DTOs;

public record RegisterResult(
    bool Success,
    int? ClientId,
    string? ErrorCode
);