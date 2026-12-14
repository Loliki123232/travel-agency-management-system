using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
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
            _host = Host.CreateDefaultBuilder()
                .UseContentRoot(AppContext.BaseDirectory)
                .ConfigureServices((context, services) =>
                {
                    var setting = context.Configuration["TravelAgencyApi:BaseUrl"] ?? "http://127.0.0.1:5080/";
                    var uri = new Uri(setting.TrimEnd('/') + "/");
                    if (uri.Scheme != Uri.UriSchemeHttps && (uri.Scheme != Uri.UriSchemeHttp || !uri.IsLoopback))
                        throw new InvalidOperationException("The API address must use HTTPS or a local loopback endpoint.");

                    services.AddSingleton(_ => new AgencyApiClient(uri));
                    services.AddScoped<MainViewModel>();
                    services.AddScoped<MainWindow>();
                })
                .Build();

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6));
            await _host.Services.GetRequiredService<AgencyApiClient>().CheckHealthAsync(timeout.Token);
            _windowScope = _host.Services.CreateScope();
            _windowScope.ServiceProvider.GetRequiredService<MainWindow>().Show();
        }
        catch (Exception)
        {
            MessageBox.Show("Не удалось связаться с сервером приложения. Запустите Start.cmd или run.ps1 и проверьте адрес API.",
                "Ошибка запуска", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _windowScope?.Dispose();
        _host?.Dispose();
        base.OnExit(e);
    }
}
