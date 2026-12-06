using TravelAgencyManagementSystem.Domain.Entities;

namespace TravelAgencyManagementSystem.Services.Interfaces.Repositories;

public interface IClientRepository
{
    Task<Customer?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<Customer?> GetByEmailAsync(
        string email,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Customer customer,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Customer customer,
        CancellationToken cancellationToken = default);
}