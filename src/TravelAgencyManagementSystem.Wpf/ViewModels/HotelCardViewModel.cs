using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Wpf.ViewModels;

public partial class HotelCardViewModel : ObservableObject
{
    public HotelCardViewModel(Hotel hotel)
    {
        Id = hotel.Id;
        Name = hotel.Name;
        City = hotel.City;
        Address = hotel.Address;
        Description = hotel.Description;
        NightlyRate = hotel.BasePricePerNight;
        Category = GetCategoryName(hotel.Category);
        Stars = hotel.Category switch
        {
            HotelCategory.ThreeStars => 3,
            HotelCategory.FourStars => 4,
            HotelCategory.FiveStars => 5,
            _ => 0
        };

        Price = $"{hotel.BasePricePerNight.ToString("N2", CultureInfo.CurrentCulture)} ₽ / ночь";

        Services = hotel.Services.Count == 0
            ? "Дополнительные услуги не указаны"
            : string.Join(" • ", hotel.Services.Select(service => service.Name));

        foreach (var service in hotel.Services)
        {
            ServiceDetails.Add(new HotelServiceCardViewModel(service));
        }
    }

    public Guid Id { get; }
    public string Name { get; }
    public string? City { get; }
    public string? Address { get; }
    public string? Description { get; }
    public decimal NightlyRate { get; }
    public string Category { get; }
    public int Stars { get; }
    public string Price { get; }
    public string Services { get; }

    public ObservableCollection<HotelServiceCardViewModel> ServiceDetails { get; } = [];

    [ObservableProperty]
    private bool _isSelected;

    private static string GetCategoryName(HotelCategory category)
    {
        return category switch
        {
            HotelCategory.ThreeStars => "★★★  3 звезды",
            HotelCategory.FourStars => "★★★★  4 звезды",
            HotelCategory.FiveStars => "★★★★★  5 звёзд",
            _ => "Категория не указана"
        };
    }
}