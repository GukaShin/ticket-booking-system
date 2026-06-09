namespace TicketSystem.Application.Messaging;

/// <summary>
/// Published when a user submits payment for a reservation. Consumed by the Worker
/// which simulates a payment gateway and confirms or releases the seat.
/// </summary>
public record PaymentRequested(
    Guid PaymentId,
    Guid ReservationId,
    Guid SeatId,
    Guid EventId,
    Guid UserId,
    decimal Amount);

public record PaymentSucceeded(
    Guid PaymentId,
    Guid ReservationId,
    Guid SeatId,
    Guid EventId,
    Guid UserId);

public record PaymentFailed(
    Guid PaymentId,
    Guid ReservationId,
    Guid SeatId,
    Guid EventId,
    string Reason);
