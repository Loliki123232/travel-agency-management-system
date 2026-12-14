using Microsoft.EntityFrameworkCore;
using TravelAgencyManagementSystem.Data.Context;

namespace TravelAgencyManagementSystem.Data.Seed;

public static class DemoDataSeeder
{
    public static async Task RefreshAsync(TourDbContext db, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Serializes two refresh requests without changing any existing catalog rows.
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(43820911)", cancellationToken);
        await HotelDataSeeder.SeedAsync(db, cancellationToken);
        await TransportDataSeeder.SeedAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
