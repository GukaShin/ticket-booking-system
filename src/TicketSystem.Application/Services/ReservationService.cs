using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TicketSystem.Application.Common.Exceptions;
using TicketSystem.Application.Common.Interfaces;
using TicketSystem.Application.Common.Metrics;
using TicketSystem.Application.Common.Settings;
using TicketSystem.Application.DTOs;
using TicketSystem.Domain.Entities;
using TicketSystem.Domain.Enums;

namespace TicketSystem.Application.Services;

public interface IReservationService
{
    Task<ReserveSeatResponse> ReserveSeatAsync(Guid seatId, Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<ReservationDto>> GetMyReservationsAsync(Guid userId, CancellationToken ct = default);
}

public class ReservationService : IReservationService
{
    private readonly IApplicationDbContext _db;
    private readonly ISeatRepository _seats;
    private readonly IDistributedLock _lock;
    private readonly ISeatNotifier _notifier;
    private readonly IRequestCounter _counter;
    private readonly ICacheService _cache;
    private readonly AppMetrics _metrics;
    private readonly ReservationOptions _options;
    private readonly ILogger<ReservationService> _logger;

    public ReservationService(
        IApplicationDbContext db,
        ISeatRepository seats,
        IDistributedLock distributedLock,
        ISeatNotifier notifier,
        IRequestCounter counter,
        ICacheService cache,
        AppMetrics metrics,
        IOptions<ReservationOptions> options,
        ILogger<ReservationService> logger)
    {
        _db = db;
        _seats = seats;
        _lock = distributedLock;
        _notifier = notifier;
        _counter = counter;
        _cache = cache;
        _metrics = metrics;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<ReserveSeatResponse> ReserveSeatAsync(Guid seatId, Guid userId, CancellationToken ct = default)
    {
        // Cheap pre-check to fail fast and fetch price/event metadata.
        var seat = await _db.Seats.AsNoTracking().FirstOrDefaultAsync(s => s.Id == seatId, ct)
            ?? throw new NotFoundException("Seat not found.");

        if (seat.Status == SeatStatus.Confirmed)
            throw new ConflictException("Seat is already sold.");

        var until = DateTimeOffset.UtcNow.AddSeconds(_options.HoldSeconds);

        // Layer 1: Redis lock serializes hot contention on this seat and short-circuits losers.
        await using var handle = await _lock.AcquireAsync($"seat-lock:{seatId}", TimeSpan.FromSeconds(5), ct);
        if (handle is null)
        {
            _metrics.DoubleBookingBlocked();
            await _counter.IncrementDoubleBookingBlockedAsync(ct);
            throw new ConflictException("Seat is currently being reserved by another user.");
        }

        // Layer 2 (source of truth): atomic conditional UPDATE. Only one caller gets rows-affected = 1.
        var won = await _seats.TryReserveAsync(seatId, userId, until, ct);
        if (!won)
        {
            _metrics.DoubleBookingBlocked();
            await _counter.IncrementDoubleBookingBlockedAsync(ct);
            _logger.LogInformation("Double-booking blocked for seat {SeatId} (user {UserId})", seatId, userId);
            throw new ConflictException("Seat is no longer available.");
        }

        var reservation = new Reservation
        {
            SeatId = seatId,
            EventId = seat.EventId,
            UserId = userId,
            Status = ReservationStatus.Active,
            ExpiresAt = until
        };
        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync(ct);

        await _cache.RemoveAsync("events:list", ct);
        await _notifier.SeatUpdatedAsync(new SeatUpdate(seat.EventId, seatId, SeatStatus.Reserved, until), ct);
        _metrics.ReservationMade();

        _logger.LogInformation("Seat {SeatId} reserved by {UserId} until {Until:o}", seatId, userId, until);
        return new ReserveSeatResponse(reservation.Id, seatId, until, seat.Price);
    }

    public async Task<IReadOnlyList<ReservationDto>> GetMyReservationsAsync(Guid userId, CancellationToken ct = default)
    {
        return await _db.Reservations
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReservationDto(
                r.Id,
                r.SeatId,
                r.EventId,
                r.Seat!.Event!.Name,
                r.Seat!.Section + "-" + r.Seat.Row + r.Seat.Number,
                r.Seat!.Price,
                r.Status,
                r.ExpiresAt))
            .ToListAsync(ct);
    }
}
