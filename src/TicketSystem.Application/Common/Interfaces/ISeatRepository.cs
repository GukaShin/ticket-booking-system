namespace TicketSystem.Application.Common.Interfaces;

public record ReleasedSeat(Guid SeatId, Guid EventId);

/// <summary>
/// Encapsulates the atomic, race-safe seat state transitions that guarantee no double-booking.
/// All methods rely on conditional SQL UPDATEs (rows-affected = 1 means the caller won).
/// </summary>
public interface ISeatRepository
{
    /// <summary>
    /// Atomically transitions a seat from Available to Reserved.
    /// Returns true only for the single caller that won the race.
    /// </summary>
    Task<bool> TryReserveAsync(Guid seatId, Guid userId, DateTimeOffset reservedUntil, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically transitions a seat from Reserved (held by the given user) to Confirmed.
    /// </summary>
    Task<bool> TryConfirmAsync(Guid seatId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Releases a single reserved seat back to Available (e.g. on failed payment).
    /// </summary>
    Task<bool> ReleaseAsync(Guid seatId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Releases all expired reservations whose hold has elapsed. Returns the affected seats.
    /// </summary>
    Task<IReadOnlyList<ReleasedSeat>> ReleaseExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken = default);
}
