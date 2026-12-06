using TravelAgencyManagementSystem.Contracts.DTOs;

namespace TravelAgencyManagementSystem.Services.Interfaces;

public interface IDistanceService
{
    Task<CalculateDistanceResult> GetDistanceKmAsync(
        CalculateDistanceRequest request,
        CancellationToken cancellationToken = default);
}