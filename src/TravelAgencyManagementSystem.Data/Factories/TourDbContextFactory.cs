
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using TravelAgencyManagementSystem.Data.Context;

namespace TravelAgencyManagementSystem.Data.Factories;

public class TourDbContextFactory
    : IDesignTimeDbContextFactory<TourDbContext>
{
    public TourDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable(
                "ConnectionStrings__DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Не найдена переменная окружения " +
                "ConnectionStrings__DefaultConnection.");
        }

        var options = new DbContextOptionsBuilder<TourDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new TourDbContext(options);
    }
}
