namespace TravelAgencyManagementSystem.Contracts.DTOs;

public record LoginResult(
    bool Success,
    ClientDto? Client,
    string? ErrorCode
);