using TicketSystem.Domain.Enums;

namespace TicketSystem.Application.DTOs;

public record ReserveSeatResponse(
    Guid ReservationId,
    Guid SeatId,
    DateTimeOffset ExpiresAt,
    decimal Price);

public record ReservationDto(
    Guid Id,
    Guid SeatId,
    Guid EventId,
    string EventName,
    string SeatLabel,
    decimal Price,
    ReservationStatus Status,
    DateTimeOffset ExpiresAt);
