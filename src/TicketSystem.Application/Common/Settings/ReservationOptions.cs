namespace TicketSystem.Application.Common.Settings;

public class ReservationOptions
{
    public const string SectionName = "Reservation";

    /// <summary>How long a seat hold lasts before it expires. Defaults to 2 minutes per business rules.</summary>
    public int HoldSeconds { get; set; } = 120;

    /// <summary>How often the background sweeper checks for expired reservations.</summary>
    public int SweepIntervalSeconds { get; set; } = 2;
}
