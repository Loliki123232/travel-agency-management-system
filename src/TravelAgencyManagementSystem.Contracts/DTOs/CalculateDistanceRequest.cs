namespace TravelAgencyManagementSystem.Contracts.DTOs;

public record CalculateDistanceRequest(
    string FromCity,
    string ToCity,
    bool UseRoadNetwork = true
);