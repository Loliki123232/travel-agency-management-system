namespace TravelAgencyManagementSystem.Domain.Enums;

public static class TripStatusRules
{
    public static bool CanTransition(TripStatus current, TripStatus target) =>
        (current, target) switch
        {
            (TripStatus.Draft, TripStatus.Confirmed or TripStatus.Rejected or TripStatus.Cancelled) => true,
            (TripStatus.Confirmed, TripStatus.Paid or TripStatus.Cancelled) => true,
            _ => false
        };
}
