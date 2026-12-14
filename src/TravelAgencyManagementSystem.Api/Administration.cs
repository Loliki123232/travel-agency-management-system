using Microsoft.EntityFrameworkCore;
using TravelAgencyManagementSystem.Data.Context;
using TravelAgencyManagementSystem.Domain.Entities;

namespace TravelAgencyManagementSystem.Api;

internal static class Administration
{
    private const string AdministrationLock = "SELECT pg_advisory_xact_lock(43820912)";
    private const string DemoAdminEmail = "testadmin@gmail.com";
    private const string DemoAdminPasswordHash = "$2a$11$FxOQnSeapEvggUUtR66bROo1/KO6wEhhJV6prtZWjPpzoMPxCv6YK";

    public static async Task<bool> CreateDemoAdminIfEmptyAsync(TourDbContext db, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync(AdministrationLock, cancellationToken);
        if (await db.Customers.AnyAsync(cancellationToken))
            return false;

        db.Customers.Add(new Customer
        {
            Email = DemoAdminEmail,
            PasswordHash = DemoAdminPasswordHash,
            IsAdmin = true
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public static async Task<bool> GrantFirstAdminAsync(TourDbContext db, string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync(AdministrationLock, cancellationToken);
        if (await db.Customers.AnyAsync(c => c.IsAdmin, cancellationToken))
            return false;

        var count = await db.Customers.Where(c => c.Email == normalized)
            .ExecuteUpdateAsync(c => c.SetProperty(item => item.IsAdmin, true), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return count == 1;
    }
}
