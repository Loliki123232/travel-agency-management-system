
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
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

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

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

                services.AddSingleton<MainViewModel>();
                services.AddSingleton<MainWindow>();
            })
            .Build();

        await _host.StartAsync();

        // Создаём отдельную область зависимостей
        // для работы с базой данных.
        using (var scope = _host.Services.CreateScope())
        {
            try
            {
                var dbContext = scope.ServiceProvider
                    .GetRequiredService<TourDbContext>();

                await HotelDataSeeder.SeedAsync(dbContext);
                await TransportDataSeeder.SeedAsync(dbContext);
            }
            catch (Exception)
            {
                MessageBox.Show(
                    "Не удалось подготовить каталог отелей. " +
                    "Проверьте, запущен ли PostgreSQL в Docker.",
                    "Ошибка подключения к базе данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        var mainWindow = _host.Services
            .GetRequiredService<MainWindow>();

        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            _host.StopAsync().GetAwaiter().GetResult();
            _host.Dispose();
        }

        base.OnExit(e);
    }
}
