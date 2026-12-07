using System.Globalization;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Wpf.ViewModels;

public class HotelServiceCardViewModel
{
    public HotelServiceCardViewModel(HotelService service)
    {
        Name = service.Name;
        Category = GetCategoryName(service.Category);
        Price = $"{service.Price.ToString("N2", CultureInfo.CurrentCulture)} ₽";
    }

    public string Name { get; }
    public string Category { get; }
    public string Price { get; }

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