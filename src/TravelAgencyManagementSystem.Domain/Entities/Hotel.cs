using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Domain.Entities;

public class Hotel
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? City { get; set; }
    public string? Address { get; set; }
    public string? Description { get; set; }

    public HotelCategory Category { get; set; }

    public decimal BasePricePerNight { get; set; }

    public ICollection<HotelService> Services { get; set; } = new List<HotelService>();
}