using Microsoft.EntityFrameworkCore;
using TravelAgencyManagementSystem.Data.Context;
using TravelAgencyManagementSystem.Services.Services;

namespace TravelAgencyManagementSystem.Api;

internal static class Administration
{
    public static async Task<bool> GrantFirstAdminAsync(TourDbContext db, string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(43820912)", cancellationToken);
        if (await db.Customers.AnyAsync(c => c.IsAdmin, cancellationToken))
            return false;

        var count = await db.Customers.Where(c => c.Email == normalized)
            .ExecuteUpdateAsync(c => c.SetProperty(item => item.IsAdmin, true), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return count == 1;
    }
}
