
using Microsoft.EntityFrameworkCore;
using TravelAgencyManagementSystem.Data.Context;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Services.Interfaces.Repositories;

namespace TravelAgencyManagementSystem.Data.Repositories;

public class ClientRepository : IClientRepository
{
    private readonly TourDbContext _context;

    public ClientRepository(TourDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Customer>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Customers.AsNoTracking()
            .OrderBy(customer => customer.LastName)
            .ThenBy(customer => customer.FirstName)
            .ToListAsync(cancellationToken);
    }

    public async Task<Customer?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(
                customer => customer.Id == id,
                cancellationToken);
    }

    public async Task<Customer?> GetByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        return await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(
                customer => customer.Email == email,
                cancellationToken);
    }

    public async Task AddAsync(
        Customer customer,
        CancellationToken cancellationToken = default)
    {
        await _context.Customers.AddAsync(customer, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        Customer customer,
        CancellationToken cancellationToken = default)
    {
        var updated = await _context.Customers
            .Where(existing => existing.Id == customer.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(existing => existing.FirstName, customer.FirstName)
                .SetProperty(existing => existing.LastName, customer.LastName)
                .SetProperty(existing => existing.MiddleName, customer.MiddleName)
                .SetProperty(existing => existing.Phone, customer.Phone)
                .SetProperty(existing => existing.PassportNumber, customer.PassportNumber), cancellationToken);

        if (updated == 0)
        {
            throw new DbUpdateConcurrencyException("The customer profile no longer exists.");
        }
    }

    public async Task<bool> TryUpdatePasswordHashAsync(int id, string previousHash, string newHash,
        CancellationToken cancellationToken = default) =>
        await _context.Customers.Where(c => c.Id == id && c.PasswordHash == previousHash)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(c => c.PasswordHash, newHash)
                .SetProperty(c => c.PasswordResetHash, (string?)null)
                .SetProperty(c => c.PasswordResetExpiresUtc, (DateTime?)null), cancellationToken) == 1;

    public async Task<bool> TryStartPasswordResetAsync(int id, string hash, DateTime requestedUtc, DateTime expiresUtc,
        CancellationToken cancellationToken)
    {
        var requestAllowedAt = requestedUtc.AddMinutes(-1);
        return await _context.Customers.Where(c => c.Id == id &&
                (c.PasswordResetRequestedUtc == null || c.PasswordResetRequestedUtc <= requestAllowedAt))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(c => c.PasswordResetHash, hash)
                .SetProperty(c => c.PasswordResetRequestedUtc, requestedUtc)
                .SetProperty(c => c.PasswordResetExpiresUtc, expiresUtc)
                .SetProperty(c => c.PasswordResetAttempts, 0), cancellationToken) == 1;
    }

    public async Task<bool> TryUsePasswordResetAttemptAsync(int id, string hash, DateTime nowUtc,
        CancellationToken cancellationToken) =>
        await _context.Customers.Where(c => c.Id == id && c.PasswordResetHash == hash &&
                c.PasswordResetExpiresUtc > nowUtc && c.PasswordResetAttempts < 5)
            .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.PasswordResetAttempts,
                c => c.PasswordResetAttempts + 1), cancellationToken) == 1;

    public async Task<bool> TryCompletePasswordResetAsync(int id, string resetHash, string newPasswordHash, DateTime nowUtc,
        CancellationToken cancellationToken) =>
        await _context.Customers.Where(c => c.Id == id && c.PasswordResetHash == resetHash &&
                c.PasswordResetExpiresUtc > nowUtc)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(c => c.PasswordHash, newPasswordHash)
                .SetProperty(c => c.PasswordResetHash, (string?)null)
                .SetProperty(c => c.PasswordResetExpiresUtc, (DateTime?)null), cancellationToken) == 1;


    public async Task<bool> TrySetAdminRoleAsync(int actorId, int targetId, bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        if (actorId == targetId) return false;

        await using var transaction = await _context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var authorized = await _context.Customers.AnyAsync(c => c.Id == actorId && c.IsAdmin, cancellationToken);
        if (!authorized) return false;

        var updated = await _context.Customers.Where(c => c.Id == targetId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.IsAdmin, isAdmin), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return updated == 1;
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await _context.Customers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (customer is null) return;
        _context.Customers.Remove(customer);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
