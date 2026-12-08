using TravelAgencyManagementSystem.Domain.Entities;

namespace TravelAgencyManagementSystem.Services.Interfaces.Repositories;

public interface ITripRepository
{
    Task<bool> TryChangeStatusAsync(Guid id,
        TravelAgencyManagementSystem.Domain.Enums.TripStatus expected,
        TravelAgencyManagementSystem.Domain.Enums.TripStatus target, int actorId, string? reason,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Trip>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Trip?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Trip>> GetByCustomerIdAsync(
        int customerId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Trip trip,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Trip trip,
        CancellationToken cancellationToken = default);
}