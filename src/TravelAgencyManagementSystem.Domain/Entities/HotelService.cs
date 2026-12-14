using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Domain.Entities;

public class HotelService
{
    public Guid Id { get; set; }

    public Guid HotelId { get; set; }

    public string Name { get; set; } = string.Empty;

    public HotelServiceCategory Category { get; set; }

    public decimal Price { get; set; }

    public decimal CalculatePrice(int nights) => Category == HotelServiceCategory.Meal ? Price * nights : Price;
}
