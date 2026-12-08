using TravelAgencyManagementSystem.Domain.Entities;

namespace TravelAgencyManagementSystem.Services.Interfaces.Repositories;

public interface IClientRepository
{
    Task<IReadOnlyList<Customer>> GetAllAsync(CancellationToken cancellationToken = default);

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

    Task<bool> TryUpdatePasswordHashAsync(int id, string previousHash, string newHash,
        CancellationToken cancellationToken = default);

    Task<bool> TryStartPasswordResetAsync(int id, string hash, DateTime requestedUtc, DateTime expiresUtc,
        CancellationToken cancellationToken);
    Task<bool> TryUsePasswordResetAttemptAsync(int id, string hash, DateTime nowUtc,
        CancellationToken cancellationToken);
    Task<bool> TryCompletePasswordResetAsync(int id, string resetHash, string newPasswordHash, DateTime nowUtc,
        CancellationToken cancellationToken);

    Task<bool> TrySetAdminRoleAsync(int actorId, int targetId, bool isAdmin, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}