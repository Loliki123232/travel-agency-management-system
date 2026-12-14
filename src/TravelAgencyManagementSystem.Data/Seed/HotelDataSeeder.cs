
using Microsoft.EntityFrameworkCore;
using TravelAgencyManagementSystem.Data.Context;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Data.Seed;

public static class HotelDataSeeder
{
    public static async Task SeedAsync(
        TourDbContext context,
        CancellationToken cancellationToken = default)
    {
        var cities = await context.Hotels.Select(hotel => hotel.City).ToListAsync(cancellationToken);
        var hotels = new List<Hotel>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Grand Moscow Hotel",
                City = "Москва",
                Category = HotelCategory.FiveStars,
                BasePricePerNight = 12500m,
                Services =
                [
                    new HotelService
                    {
                        Id = Guid.NewGuid(),
                        Name = "Завтрак «шведский стол»",
                        Category = HotelServiceCategory.Meal,
                        Price = 1500m
                    },
                    new HotelService
                    {
                        Id = Guid.NewGuid(),
                        Name = "Спа и бассейн",
                        Category = HotelServiceCategory.Amenity,
                        Price = 2500m
                    },
                    new HotelService
                    {
                        Id = Guid.NewGuid(),
                        Name = "Обзорная экскурсия по городу",
                        Category = HotelServiceCategory.Excursion,
                        Price = 3000m
                    }
                ]
            },

            new()
            {
                Id = Guid.NewGuid(),
                Name = "Nevsky Palace",
                City = "Санкт-Петербург",
                Category = HotelCategory.FiveStars,
                BasePricePerNight = 11000m,
                Services =
                [
                    new HotelService
                    {
                        Id = Guid.NewGuid(),
                        Name = "Завтрак",
                        Category = HotelServiceCategory.Meal,
                        Price = 1200m
                    },
                    new HotelService
                    {
                        Id = Guid.NewGuid(),
                        Name = "Фитнес-центр",
                        Category = HotelServiceCategory.Amenity,
                        Price = 800m
                    }
                ]
            },

            new()
            {
                Id = Guid.NewGuid(),
                Name = "Kazan Riviera",
                City = "Казань",
                Category = HotelCategory.FourStars,
                BasePricePerNight = 7500m,
                Services =
                [
                    new HotelService
                    {
                        Id = Guid.NewGuid(),
                        Name = "Завтрак",
                        Category = HotelServiceCategory.Meal,
                        Price = 900m
                    },
                    new HotelService
                    {
                        Id = Guid.NewGuid(),
                        Name = "Аквапарк",
                        Category = HotelServiceCategory.Amenity,
                        Price = 1800m
                    },
                    new HotelService
                    {
                        Id = Guid.NewGuid(),
                        Name = "Экскурсия по Казани",
                        Category = HotelServiceCategory.Excursion,
                        Price = 2000m
                    }
                ]
            },

            new()
            {
                Id = Guid.NewGuid(),
                Name = "Sochi Sea Resort",
                City = "Сочи",
                Category = HotelCategory.FourStars,
                BasePricePerNight = 8200m,
                Services =
                [
                    new HotelService
                    {
                        Id = Guid.NewGuid(),
                        Name = "Полупансион",
                        Category = HotelServiceCategory.Meal,
                        Price = 1700m
                    },
                    new HotelService
                    {
                        Id = Guid.NewGuid(),
                        Name = "Доступ к бассейну",
                        Category = HotelServiceCategory.Amenity,
                        Price = 1000m
                    }
                ]
            },

            new()
            {
                Id = Guid.NewGuid(),
                Name = "Baikal Comfort",
                City = "Иркутск",
                Category = HotelCategory.ThreeStars,
                BasePricePerNight = 4200m,
                Services =
                [
                    new HotelService
                    {
                        Id = Guid.NewGuid(),
                        Name = "Континентальный завтрак",
                        Category = HotelServiceCategory.Meal,
                        Price = 600m
                    },
                    new HotelService
                    {
                        Id = Guid.NewGuid(),
                        Name = "Экскурсия на Байкал",
                        Category = HotelServiceCategory.Excursion,
                        Price = 3500m
                    }
                ]
            },

            new()
            {
                Id = Guid.NewGuid(),
                Name = "Golden Ring Inn",
                City = "Владимир",
                Category = HotelCategory.ThreeStars,
                BasePricePerNight = 3800m,
                Services =
                [
                    new HotelService
                    {
                        Id = Guid.NewGuid(),
                        Name = "Завтрак",
                        Category = HotelServiceCategory.Meal,
                        Price = 500m
                    },
                    new HotelService
                    {
                        Id = Guid.NewGuid(),
                        Name = "Экскурсия по историческому центру",
                        Category = HotelServiceCategory.Excursion,
                        Price = 1200m
                    }
                ]
            }
        };

        hotels.AddRange(new[] { "Краснодар", "Новороссийск", "Кронштадт" }.Select(city => new Hotel
        {
            Id = Guid.NewGuid(), Name = $"Гостиница «{city}»", City = city,
            Category = HotelCategory.ThreeStars, BasePricePerNight = 4200
        }));

        foreach (var hotel in hotels.Where(hotel => !cities.Contains(hotel.City, StringComparer.OrdinalIgnoreCase)))
        {
            context.Hotels.Add(hotel);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
