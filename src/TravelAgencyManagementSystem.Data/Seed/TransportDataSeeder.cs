
using Microsoft.EntityFrameworkCore;
using TravelAgencyManagementSystem.Data.Context;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Data.Seed;

public static class TransportDataSeeder
{
    public static async Task SeedAsync(
        TourDbContext context,
        CancellationToken cancellationToken = default)
    {
        // Если транспорт уже есть, повторно данные не добавляем.
        if (await context.Transports.AnyAsync(cancellationToken))
        {
            return;
        }

        // Используем UTC, поскольку PostgreSQL хранит даты
        // в столбцах timestamp with time zone.
        var firstDeparture = DateTime.UtcNow.Date.AddDays(7);

        var transports = new List<Transport>
        {
            // Самолёты
            new()
            {
                Id = Guid.NewGuid(),
                Type = TransportType.Plane,
                DepartureCity = "Москва",
                ArrivalCity = "Сочи",
                DepartureDate = firstDeparture.AddHours(8),
                ArrivalDate = firstDeparture.AddHours(10),
                PricePerKilometer = 6.00m
            },
            new()
            {
                Id = Guid.NewGuid(),
                Type = TransportType.Plane,
                DepartureCity = "Санкт-Петербург",
                ArrivalCity = "Казань",
                DepartureDate = firstDeparture.AddDays(1).AddHours(9),
                ArrivalDate = firstDeparture.AddDays(1).AddHours(11),
                PricePerKilometer = 6.00m
            },

            // Поезда
            new()
            {
                Id = Guid.NewGuid(),
                Type = TransportType.Train,
                DepartureCity = "Москва",
                ArrivalCity = "Санкт-Петербург",
                DepartureDate = firstDeparture.AddDays(2).AddHours(20),
                ArrivalDate = firstDeparture.AddDays(3).AddHours(4),
                PricePerKilometer = 2.50m
            },
            new()
            {
                Id = Guid.NewGuid(),
                Type = TransportType.Train,
                DepartureCity = "Казань",
                ArrivalCity = "Москва",
                DepartureDate = firstDeparture.AddDays(3).AddHours(18),
                ArrivalDate = firstDeparture.AddDays(4).AddHours(6),
                PricePerKilometer = 2.50m
            },

            // Автобусы
            new()
            {
                Id = Guid.NewGuid(),
                Type = TransportType.Bus,
                DepartureCity = "Сочи",
                ArrivalCity = "Краснодар",
                DepartureDate = firstDeparture.AddDays(4).AddHours(9),
                ArrivalDate = firstDeparture.AddDays(4).AddHours(13),
                PricePerKilometer = 4.00m
            },
            new()
            {
                Id = Guid.NewGuid(),
                Type = TransportType.Bus,
                DepartureCity = "Москва",
                ArrivalCity = "Владимир",
                DepartureDate = firstDeparture.AddDays(5).AddHours(10),
                ArrivalDate = firstDeparture.AddDays(5).AddHours(13),
                PricePerKilometer = 4.00m
            },

            // Корабли
            new()
            {
                Id = Guid.NewGuid(),
                Type = TransportType.Ship,
                DepartureCity = "Сочи",
                ArrivalCity = "Новороссийск",
                DepartureDate = firstDeparture.AddDays(6).AddHours(8),
                ArrivalDate = firstDeparture.AddDays(6).AddHours(14),
                PricePerKilometer = 4.00m
            },
            new()
            {
                Id = Guid.NewGuid(),
                Type = TransportType.Ship,
                DepartureCity = "Санкт-Петербург",
                ArrivalCity = "Кронштадт",
                DepartureDate = firstDeparture.AddDays(7).AddHours(9),
                ArrivalDate = firstDeparture.AddDays(7).AddHours(12),
                PricePerKilometer = 4.00m
            }
        };

        await context.Transports.AddRangeAsync(
            transports,
            cancellationToken);

        await context.SaveChangesAsync(cancellationToken);
    }
}
