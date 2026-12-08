using Microsoft.Extensions.DependencyInjection;
using TravelAgencyManagementSystem.Services.Interfaces;
using TravelAgencyManagementSystem.Services.Services;

namespace TravelAgencyManagementSystem.Services.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<PasswordResetService>();
        services.AddScoped<ITripService, TripService>();
        services.AddScoped<ITransportPricingService, TransportPricingService>();
        services.AddScoped<IHotelPricingService, HotelPricingService>();

        return services;
    }
}