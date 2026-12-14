
using Microsoft.Extensions.DependencyInjection;
using TravelAgencyManagementSystem.Infrastructure.Services;
using TravelAgencyManagementSystem.Services.Interfaces;

namespace TravelAgencyManagementSystem.Infrastructure.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services)
    {
        services.AddHttpClient("Nominatim", client =>
        {
            client.DefaultRequestHeaders.UserAgent.ParseAdd(
                "TravelAgencyManagementSystem/1.0 (desktop coursework application)");
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        services.AddHttpClient("OSRM", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        services.AddSingleton<IDistanceService, DistanceService>();
        services.AddSingleton<IPasswordResetEmail, SmtpPasswordResetEmail>();

        return services;
    }
}
