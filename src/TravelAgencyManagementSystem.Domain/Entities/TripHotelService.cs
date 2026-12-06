namespace TravelAgencyManagementSystem.Domain.Entities;

public class TripHotelService
{
    public Guid TripId { get; set; }

    public Guid HotelServiceId { get; set; }

    public decimal PriceAtBooking { get; set; }

    public Trip Trip { get; set; } = null!;

    public HotelService HotelService { get; set; } = null!;
}