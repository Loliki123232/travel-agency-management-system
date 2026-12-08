using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Domain.Entities;

public class TripStatusChange
{
    public long Id { get; set; }
    public Guid TripId { get; set; }
    public int ActorId { get; set; }
    public TripStatus? PreviousStatus { get; set; }
    public TripStatus Status { get; set; }
    public DateTime ChangedAtUtc { get; set; }
    public string? Reason { get; set; }
}
