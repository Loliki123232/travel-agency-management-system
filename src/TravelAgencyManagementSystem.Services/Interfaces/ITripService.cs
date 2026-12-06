using TravelAgencyManagementSystem.Contracts.DTOs;

namespace TravelAgencyManagementSystem.Services.Interfaces;

public interface ITripService
{
    Task<OperationResult> CreateAsync(
        CreateTripRequest request,
        CancellationToken cancellationToken = default);

    Task<OperationResult> CancelAsync(
        Guid tripId,
        CancellationToken cancellationToken = default);
}