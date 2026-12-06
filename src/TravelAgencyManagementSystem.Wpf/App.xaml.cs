
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Windows;
using TravelAgencyManagementSystem.Data.DependencyInjection;
using TravelAgencyManagementSystem.Infrastructure.DependencyInjection;
using TravelAgencyManagementSystem.Services.DependencyInjection;
using TravelAgencyManagementSystem.Wpf.ViewModels;

namespace TravelAgencyManagementSystem.Wpf;

public partial class App : Application
{
    private IHost? _host;

    protected override void OnStartup(StartupEventArgs e)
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

                // Регистрация PostgreSQL и репозиториев.
                services.AddDataServices(connectionString);

                // Регистрация бизнес-сервисов.
                services.AddApplicationServices();

                // Регистрация внешних интеграций.
                services.AddInfrastructureServices();

                // Регистрация WPF-компонентов.
                services.AddSingleton<MainViewModel>();
                services.AddSingleton<MainWindow>();
            })
            .Build();

        _host.Start();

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
