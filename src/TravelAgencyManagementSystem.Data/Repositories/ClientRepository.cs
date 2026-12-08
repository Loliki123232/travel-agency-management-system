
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
        var profile = _context.Attach(customer);
        profile.Property(c => c.FirstName).IsModified = true;
        profile.Property(c => c.LastName).IsModified = true;
        profile.Property(c => c.MiddleName).IsModified = true;
        profile.Property(c => c.Phone).IsModified = true;
        profile.Property(c => c.PassportNumber).IsModified = true;
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            profile.State = EntityState.Detached;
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


    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await _context.Customers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (customer is null) return;
        _context.Customers.Remove(customer);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
