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

    public static bool MatchesCity(string? city, string? destination) =>
        !string.IsNullOrWhiteSpace(city) && !string.IsNullOrWhiteSpace(destination) &&
        string.Equals(city.Trim(), destination.Trim(), StringComparison.OrdinalIgnoreCase);

    public ICollection<HotelService> Services { get; set; } = new List<HotelService>();
}