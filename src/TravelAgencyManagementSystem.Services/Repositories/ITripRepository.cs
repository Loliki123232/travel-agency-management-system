using TravelAgencyManagementSystem.Domain.Entities;

namespace TravelAgencyManagementSystem.Services.Interfaces.Repositories;

public interface ITripRepository
{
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