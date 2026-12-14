
using System.ComponentModel.DataAnnotations.Schema;
using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Domain.Entities;

public class Trip
{
    public Guid Id { get; set; }

    public int CustomerId { get; set; }

    public Guid HotelId { get; set; }

    public Hotel Hotel { get; set; } = null!;

    public Guid TransportId { get; set; }

    public Transport Transport { get; set; } = null!;

    public ICollection<TripHotelService> SelectedServices { get; set; }
        = new List<TripHotelService>();

    public TransportType TransportType { get; set; }

    public string FromCity { get; set; } = string.Empty;

    public string ToCity { get; set; } = string.Empty;

    public decimal TransportPrice { get; set; }

    public decimal HotelPrice { get; set; }

    public decimal TotalPrice { get; set; }

    public DateTime DepartureDate { get; set; }

    public DateOnly? CheckInDate { get; set; }

    public int Nights { get; set; }

    public ICollection<TripStatusChange> History { get; set; } = new List<TripStatusChange>();

    [NotMapped]
    public DateTime? PaidAtUtc { get; set; }

    public TripStatus Status { get; set; }
}
