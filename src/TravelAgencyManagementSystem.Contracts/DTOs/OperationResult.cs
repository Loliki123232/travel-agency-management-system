namespace TravelAgencyManagementSystem.Contracts.DTOs;

public record OperationResult(
    bool Success,
    string? ErrorCode
);