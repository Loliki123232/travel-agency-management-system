namespace TravelAgencyManagementSystem.Contracts.DTOs;

public record CalculateDistanceResult(
    bool Success,
    double? DistanceKm,
    string? ErrorCode
);