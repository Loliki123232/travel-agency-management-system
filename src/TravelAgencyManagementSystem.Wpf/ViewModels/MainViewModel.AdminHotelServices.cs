using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using TravelAgencyManagementSystem.Domain;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;
using TravelAgencyManagementSystem.Services.Interfaces.Repositories;

namespace TravelAgencyManagementSystem.Wpf.ViewModels;

public partial class MainViewModel
{
    public ObservableCollection<HotelService> AdminHotelServices { get; } = [];

    [ObservableProperty] private HotelService? _selectedAdminHotelService;
    [ObservableProperty] private string _adminHotelServiceName = string.Empty;
    [ObservableProperty] private string _adminHotelServicePrice = string.Empty;
    [ObservableProperty] private int _adminHotelServiceCategory;

    partial void OnSelectedAdminHotelServiceChanged(HotelService? value)
    {
        var service = value;
        if (service is null) return;
        AdminHotelServiceName = service.Name;
        AdminHotelServiceCategory = (int)service.Category;
        AdminHotelServicePrice = service.Price.ToString(System.Globalization.CultureInfo.CurrentCulture);
    }

    [RelayCommand]
    private void ClearAdminHotelService()
    {
        SelectedAdminHotelService = null;
        AdminHotelServiceName = string.Empty;
        AdminHotelServiceCategory = 0;
        AdminHotelServicePrice = string.Empty;
    }

    [RelayCommand]
    private async Task SaveAdminHotelServiceAsync()
    {
        if (SelectedAdminHotel is not { } hotel)
        {
            AdminMessage = "Сначала выберите отель.";
            return;
        }

        if (!InputValidation.IsCatalogLabel(AdminHotelServiceName, 150) ||
            !Enum.IsDefined((HotelServiceCategory)AdminHotelServiceCategory) ||
            !InputValidation.TryMoney(AdminHotelServicePrice, allowZero: true, out var price))
        {
            AdminMessage = "Укажите название, категорию и цену услуги.";
            return;
        }

        var selected = SelectedAdminHotelService;
        var service = new HotelService
        {
            Id = selected?.Id ?? Guid.NewGuid(), HotelId = hotel.Id, Name = AdminHotelServiceName.Trim(),
            Category = (HotelServiceCategory)AdminHotelServiceCategory, Price = price
        };
        await EditHotelServiceAsync(hotel.Id, repository => repository.SaveServiceAsync(service, selected is null),
            "Услуга сохранена.", "Не удалось сохранить услугу.");
    }

    [RelayCommand]
    private async Task DeleteAdminHotelServiceAsync()
    {
        if (SelectedAdminHotel is not { } hotel || SelectedAdminHotelService is not { } service) return;
        if (System.Windows.MessageBox.Show(System.Windows.Application.Current.MainWindow,
            $"Удалить услугу «{service.Name}»?", "Удаление услуги", System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Question) != System.Windows.MessageBoxResult.Yes) return;

        await EditHotelServiceAsync(hotel.Id, repository => repository.DeleteServiceAsync(hotel.Id, service.Id),
            "Услуга удалена.", "Не удалось удалить услугу. Возможно, она используется в бронированиях.");
    }

    private async Task EditHotelServiceAsync(Guid hotelId, Func<IHotelRepository, Task> edit, string success, string failure)
    {
        if (CurrentClient is not { IsAdmin: true } actor) return;
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var clients = scope.ServiceProvider.GetRequiredService<IClientRepository>();
            if ((await clients.GetByIdAsync(actor.Id))?.IsAdmin != true || CurrentClient?.Id != actor.Id) return;
            await edit(scope.ServiceProvider.GetRequiredService<IHotelRepository>());
            Hotels.Clear();
            if (SelectedHotel?.Id == hotelId) SelectedHotel = null;
            await LoadAdminAsync();
            SelectedAdminHotel = AdminHotels.FirstOrDefault(hotel => hotel.Id == hotelId);
            AdminMessage = success;
        }
        catch (Exception)
        {
            AdminMessage = failure;
        }
    }
}
