
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Threading.Tasks;
using System.Windows;
using TravelAgencyManagementSystem.Data.Context;
using TravelAgencyManagementSystem.Data.DependencyInjection;
using TravelAgencyManagementSystem.Data.Seed;
using TravelAgencyManagementSystem.Infrastructure.DependencyInjection;
using TravelAgencyManagementSystem.Services.DependencyInjection;
using TravelAgencyManagementSystem.Wpf.ViewModels;

namespace TravelAgencyManagementSystem.Wpf;

public partial class App : Application
{
    private IHost? _host;
    private IServiceScope? _windowScope;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            await StartApplicationAsync();
        }
        catch (Exception)
        {
            MessageBox.Show(
                "Не удалось запустить приложение. Проверьте PostgreSQL в Docker и строку подключения.",
                "Ошибка запуска",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private async Task StartApplicationAsync()
    {
        _host = Host.CreateDefaultBuilder()
            .UseContentRoot(AppContext.BaseDirectory)
            .ConfigureServices((context, services) =>
            {
                var connectionString = context.Configuration
                    .GetConnectionString("DefaultConnection");

                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    throw new InvalidOperationException(
                        "Строка подключения к PostgreSQL не настроена. " +
                        "Проверьте ConnectionStrings:DefaultConnection.");
                }

                services.AddDataServices(connectionString);
                services.AddApplicationServices();
                services.AddInfrastructureServices();

                services.AddScoped<MainViewModel>();
                services.AddScoped<MainWindow>();
            })
            .Build();

        await _host.StartAsync();

        using (var scope = _host.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<TourDbContext>();
            await dbContext.Database.MigrateAsync();
            await HotelDataSeeder.SeedAsync(dbContext);
            await TransportDataSeeder.SeedAsync(dbContext);
        }

        _windowScope = _host.Services.CreateScope();
        var mainWindow = _windowScope.ServiceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _windowScope?.Dispose();

        if (_host is not null)
        {
            _host.StopAsync().GetAwaiter().GetResult();
            _host.Dispose();
        }

        base.OnExit(e);
    }
}
