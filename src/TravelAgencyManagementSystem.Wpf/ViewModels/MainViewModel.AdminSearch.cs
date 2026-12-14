using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Wpf.ViewModels;

public partial class MainViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VisibleAdminClients))]
    private string _adminClientEmailFilter = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VisibleAdminTrips))]
    private string _adminTripSearch = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VisibleAdminTrips))]
    private int _adminTripStatusFilter;

    public IEnumerable<Customer> VisibleAdminClients => AdminClients.Where(
        client => MatchesCatalogFilter(client.Email, AdminClientEmailFilter));

    public IEnumerable<Trip> VisibleAdminTrips
    {
        get
        {
            var matches = AdminClients.Where(client => MatchesCatalogFilter(client.Email, AdminTripSearch))
                .Select(client => client.Id).ToHashSet();
            TripStatus? status = AdminTripStatusFilter switch
            {
                1 => TripStatus.Draft, 2 => TripStatus.Confirmed, 3 => TripStatus.PaymentPending,
                4 => TripStatus.Paid, 5 => TripStatus.Cancelled, 6 => TripStatus.Rejected, _ => null
            };

            return AdminTrips.Where(trip => (status is null || trip.Status == status) &&
                (matches.Contains(trip.CustomerId) || MatchesCatalogFilter(trip.FromCity, AdminTripSearch) ||
                    MatchesCatalogFilter(trip.ToCity, AdminTripSearch)));
        }
    }

    [RelayCommand]
    private async Task ToggleAdminRoleAsync()
    {
        if (CurrentClient is not { IsAdmin: true } actor || SelectedAdminClient is not { } target)
            return;
        if (actor.Id == target.Id)
        {
            AdminMessage = "Роль своей учётной записи изменить нельзя.";
            return;
        }

        var grant = !target.IsAdmin;
        var prompt = grant ? $"Назначить {target.Email} администратором?" : $"Снять права администратора у {target.Email}?";
        if (System.Windows.MessageBox.Show(System.Windows.Application.Current.MainWindow, prompt,
                "Права администратора", System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Question) != System.Windows.MessageBoxResult.Yes)
            return;

        try
        {
            var changed = await _api.SetAdminRoleAsync(target.Id, grant);
            await LoadAdminAsync();
            AdminMessage = changed ? "Роль учётной записи обновлена." : "Роль изменить не удалось.";
        }
        catch (Exception)
        {
            AdminMessage = "Не удалось изменить роль. Проверьте текущие права и повторите попытку.";
        }
    }
    [RelayCommand]
    private async Task RefreshDemoCatalogAsync()
    {
        if (CurrentClient?.IsAdmin != true) return;
        try
        {
            await _api.RefreshDemoAsync();
            Hotels.Clear();
            Transports.Clear();
            await LoadAdminAsync();
            AdminMessage = "Отсутствующие демонстрационные позиции добавлены.";
        }
        catch (Exception)
        {
            AdminMessage = "Не удалось обновить демонстрационный каталог.";
        }
    }
}
