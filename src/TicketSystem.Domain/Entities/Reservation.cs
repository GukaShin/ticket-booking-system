using TicketSystem.Domain.Enums;

namespace TicketSystem.Domain.Entities;

public class Reservation
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid SeatId { get; set; }
    public Seat? Seat { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public Guid EventId { get; set; }

    public ReservationStatus Status { get; set; } = ReservationStatus.Active;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ExpiresAt { get; set; }

    public Payment? Payment { get; set; }
}
