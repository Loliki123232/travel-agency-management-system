
using Microsoft.Extensions.DependencyInjection;
using TravelAgencyManagementSystem.Infrastructure.Services;
using TravelAgencyManagementSystem.Services.Interfaces;

namespace TravelAgencyManagementSystem.Infrastructure.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services)
    {
        services.AddHttpClient("Nominatim");
        services.AddHttpClient("OSRM");

        services.AddScoped<IDistanceService, DistanceService>();

        return services;
    }
}
