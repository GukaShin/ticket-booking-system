using TicketSystem.Domain.Enums;

namespace TicketSystem.Domain.Entities;

public class Seat
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EventId { get; set; }
    public Event? Event { get; set; }

    public string Section { get; set; } = string.Empty;
    public string Row { get; set; } = string.Empty;
    public int Number { get; set; }
    public decimal Price { get; set; }

    public SeatStatus Status { get; set; } = SeatStatus.Available;

    public Guid? ReservedByUserId { get; set; }
    public DateTimeOffset? ReservedUntil { get; set; }

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
