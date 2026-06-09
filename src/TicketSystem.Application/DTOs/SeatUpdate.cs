using TicketSystem.Domain.Enums;

namespace TicketSystem.Application.DTOs;

/// <summary>
/// Payload broadcast over SignalR to clients viewing a seat map.
/// </summary>
public record SeatUpdate(
    Guid EventId,
    Guid SeatId,
    SeatStatus Status,
    DateTimeOffset? ReservedUntil);
