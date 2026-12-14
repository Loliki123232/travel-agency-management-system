using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Wpf.ViewModels;

public partial class HotelServiceCardViewModel : ObservableObject
{
    public HotelServiceCardViewModel(HotelService service)
    {
        Id = service.Id;
        Name = service.Name;
        Category = GetCategoryName(service.Category);
        Price = $"{service.Price.ToString("N2", CultureInfo.CurrentCulture)} ₽" +
            (service.Category == HotelServiceCategory.Meal ? " / ночь" : " за услугу");
    }

    public Guid Id { get; }
    public string Name { get; }
    public string Category { get; }
    public string Price { get; }

    [ObservableProperty]
    private bool _isSelected;

    private static string GetCategoryName(HotelServiceCategory category)
    {
        return category switch
        {
            HotelServiceCategory.Meal => "Питание",
            HotelServiceCategory.Amenity => "Удобства",
            HotelServiceCategory.Excursion => "Экскурсия",
            _ => "Другая услуга"
        };
    }
}