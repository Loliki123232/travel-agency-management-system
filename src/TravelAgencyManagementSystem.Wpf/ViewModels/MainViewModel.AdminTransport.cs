using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TravelAgencyManagementSystem.Domain;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Wpf.ViewModels;

public partial class MainViewModel
{
    private const string TransportDateFormat = "dd.MM.yyyy HH:mm";

    public ObservableCollection<Transport> AdminTransports { get; } = [];

    [ObservableProperty] private Transport? _selectedAdminTransport;
    [ObservableProperty] private int _adminTransportType;
    [ObservableProperty] private string _adminDepartureCity = string.Empty;
    [ObservableProperty] private string _adminArrivalCity = string.Empty;
    [ObservableProperty] private string _adminDepartureTime = string.Empty;
    [ObservableProperty] private string _adminArrivalTime = string.Empty;
    [ObservableProperty] private string _adminTransportRate = string.Empty;
    [ObservableProperty] private string _adminRouteDistance = string.Empty;

    partial void OnSelectedAdminTransportChanged(Transport? value)
    {
        if (value is null) return;

        AdminTransportType = (int)value.Type;
        AdminDepartureCity = value.DepartureCity;
        AdminArrivalCity = value.ArrivalCity;
        AdminDepartureTime = value.DepartureDate.ToLocalTime().ToString(TransportDateFormat, CultureInfo.InvariantCulture);
        AdminArrivalTime = value.ArrivalDate.ToLocalTime().ToString(TransportDateFormat, CultureInfo.InvariantCulture);
        AdminTransportRate = value.PricePerKilometer.ToString(CultureInfo.CurrentCulture);
        AdminRouteDistance = value.RouteDistanceKm?.ToString(CultureInfo.CurrentCulture) ?? string.Empty;
    }

    [RelayCommand]
    private void ClearAdminTransport()
    {
        SelectedAdminTransport = null;
        AdminTransportType = 0;
        AdminDepartureCity = string.Empty;
        AdminArrivalCity = string.Empty;
        AdminDepartureTime = string.Empty;
        AdminArrivalTime = string.Empty;
        AdminTransportRate = string.Empty;
        AdminRouteDistance = string.Empty;
    }

    [RelayCommand]
    private async Task SaveAdminTransportAsync()
    {
        var selected = SelectedAdminTransport;
        double? distance = null;
        if (!string.IsNullOrWhiteSpace(AdminRouteDistance))
        {
            if (!InputValidation.TryDistance(AdminRouteDistance, out var kilometers))
            {
                AdminMessage = "Укажите расстояние маршрута от 0 до 100 000 км.";
                return;
            }
            distance = kilometers;
        }
        if (!Enum.IsDefined((TransportType)AdminTransportType) ||
            !InputValidation.IsCity(AdminDepartureCity) || !InputValidation.IsCity(AdminArrivalCity) ||
            string.Equals(AdminDepartureCity.Trim(), AdminArrivalCity.Trim(), StringComparison.CurrentCultureIgnoreCase) ||
            !TryParseTransportTime(AdminDepartureTime, out var departure) ||
            !TryParseTransportTime(AdminArrivalTime, out var arrival) || departure <= DateTime.UtcNow || arrival <= departure ||
            !InputValidation.TryMoney(AdminTransportRate, allowZero: false, out var rate))
        {
            AdminMessage = "Укажите разные города, корректное время рейса и положительную цену за километр.";
            return;
        }

        await EditTransportAsync(async () =>
        {
            var transport = new Transport
            {
                Id = selected?.Id ?? Guid.NewGuid(),
                Type = (TransportType)AdminTransportType,
                DepartureCity = AdminDepartureCity.Trim(),
                ArrivalCity = AdminArrivalCity.Trim(),
                DepartureDate = departure,
                ArrivalDate = arrival,
                PricePerKilometer = rate,
                RouteDistanceKm = distance
            };
            if (selected is null)
                await _api.AddTransportAsync(transport);
            else
                await _api.UpdateTransportAsync(transport);
        }, "Рейс сохранён.", "Не удалось сохранить рейс.");
    }

    [RelayCommand]
    private async Task DeleteAdminTransportAsync()
    {
        if (SelectedAdminTransport is not { } selected || CurrentClient?.IsAdmin != true)
            return;
        if (System.Windows.MessageBox.Show(
            System.Windows.Application.Current.MainWindow,
            $"Удалить рейс {selected.DepartureCity} — {selected.ArrivalCity}?",
            "Удаление рейса", System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Question) != System.Windows.MessageBoxResult.Yes)
            return;

        await EditTransportAsync(() => _api.DeleteTransportAsync(selected.Id),
            "Рейс удалён.", "Не удалось удалить рейс. Возможно, он используется в бронированиях.");
    }

    private async Task EditTransportAsync(Func<Task> edit, string success, string failure)
    {
        if (CurrentClient is not { IsAdmin: true } actor) return;
        try
        {
            if ((await _api.GetClientAsync(actor.Id))?.IsAdmin != true || CurrentClient?.Id != actor.Id)
            {
                AdminMessage = "Доступ разрешён только администраторам.";
                return;
            }

            await edit();
            Transports.Clear();
            SelectedTransport = null;
            OnPropertyChanged(nameof(VisibleTransports));
            await LoadAdminAsync();
            ClearAdminTransport();
            AdminMessage = success;
        }
        catch (Exception)
        {
            AdminMessage = failure;
        }
    }

    private static bool TryParseTransportTime(string value, out DateTime utc)
    {
        if (DateTime.TryParseExact(value.Trim(), TransportDateFormat, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var local) && !TimeZoneInfo.Local.IsInvalidTime(local))
        {
            utc = TimeZoneInfo.ConvertTimeToUtc(local);
            return true;
        }

        utc = default;
        return false;
    }
}
