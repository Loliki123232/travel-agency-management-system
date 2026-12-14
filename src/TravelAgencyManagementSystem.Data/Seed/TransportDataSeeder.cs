using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TravelAgencyManagementSystem.Data.Context;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Data.Seed;

public static class TransportDataSeeder
{
    // Demo distances are fixed so an installation can be demonstrated offline.
    private static readonly (TransportType Type, string From, string To, int Hours, decimal Rate, double Km)[] Routes =
    [
        (TransportType.Plane, "Москва", "Сочи", 3, 6, 1360),
        (TransportType.Plane, "Санкт-Петербург", "Казань", 2, 6, 1200),
        (TransportType.Train, "Москва", "Санкт-Петербург", 8, 2.5m, 650),
        (TransportType.Train, "Казань", "Москва", 12, 2.5m, 800),
        (TransportType.Bus, "Сочи", "Краснодар", 5, 4, 290),
        (TransportType.Bus, "Москва", "Владимир", 3, 4, 190),
        (TransportType.Ship, "Сочи", "Новороссийск", 6, 4, 200),
        (TransportType.Ship, "Санкт-Петербург", "Кронштадт", 3, 4, 32),
        (TransportType.Plane, "Москва", "Иркутск", 6, 6, 4200)
    ];

    public static async Task SeedAsync(TourDbContext db, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var available = await db.Transports.AsNoTracking().Where(t => t.DepartureDate > now)
            .Select(t => new { t.Type, t.DepartureCity, t.ArrivalCity }).ToListAsync(cancellationToken);

        for (var i = 0; i < Routes.Length; i++)
        {
            var route = Routes[i];
            if (available.Any(t => t.Type == route.Type && t.DepartureCity == route.From && t.ArrivalCity == route.To))
                continue;

            var departure = now.Date.AddDays(2 + i).AddHours(9);
            var identity = FormattableString.Invariant($"demo-route:{i}:{departure:yyyy-MM-dd}");
            var digest = SHA256.HashData(Encoding.UTF8.GetBytes(identity));
            db.Transports.Add(new Transport
            {
                Id = new Guid(digest.AsSpan(0, 16)), Type = route.Type,
                DepartureCity = route.From, ArrivalCity = route.To,
                DepartureDate = departure, ArrivalDate = departure.AddHours(route.Hours),
                PricePerKilometer = route.Rate, RouteDistanceKm = route.Km
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
