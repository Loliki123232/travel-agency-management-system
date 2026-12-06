using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Services.Interfaces.Repositories;

public interface ITransportRepository
{
    Task<Transport?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Transport>> FindAsync(
        TransportType? type = null,
        string? departureCity = null,
        string? arrivalCity = null,
        DateTime? departureDate = null,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Transport transport,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Transport transport,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}