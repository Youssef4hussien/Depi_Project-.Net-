namespace ParkSmart_MVC.Services;

public class ReservationOptions
{
    public const string Section = "Reservation";

    /// <summary>How long a reservation holds a spot before it expires.</summary>
    public int HoldMinutes { get; set; } = 15;

    /// <summary>How often the background service looks for expired reservations.</summary>
    public int ExpiryCheckIntervalSeconds { get; set; } = 30;

    /// <summary>Maximum active reservations a driver can have at the same time.</summary>
    public int MaxActiveReservationsPerUser { get; set; } = 2;
}
