using Microsoft.EntityFrameworkCore;
using TicketSystem.Application.Common.Interfaces;
using TicketSystem.Application.DTOs;
using TicketSystem.Domain.Enums;

namespace TicketSystem.Application.Services;

public interface IAdminService
{
    Task<AdminStatsDto> GetStatsAsync(CancellationToken ct = default);
}

public class AdminService : IAdminService
{
    private readonly IApplicationDbContext _db;
    private readonly IRequestCounter _counter;

    public AdminService(IApplicationDbContext db, IRequestCounter counter)
    {
        _db = db;
        _counter = counter;
    }

    public async Task<AdminStatsDto> GetStatsAsync(CancellationToken ct = default)
    {
        var totalRequests = await _counter.GetAsync(ct);
        var blocked = await _counter.GetDoubleBookingBlockedAsync(ct);

        var totalUsers = await _db.Users.CountAsync(ct);
        var totalEvents = await _db.Events.CountAsync(ct);

        var seatCounts = await _db.Seats
            .GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        int Count(SeatStatus status) => seatCounts.FirstOrDefault(x => x.Status == status)?.Count ?? 0;

        var available = Count(SeatStatus.Available);
        var reserved = Count(SeatStatus.Reserved);
        var confirmed = Count(SeatStatus.Confirmed);
        var totalSeats = available + reserved + confirmed;

        var activeReservations = await _db.Reservations
            .CountAsync(r => r.Status == ReservationStatus.Active && r.ExpiresAt > DateTimeOffset.UtcNow, ct);

        var ticketsSold = await _db.Tickets.CountAsync(ct);
        var revenue = await _db.Tickets.SumAsync(t => (decimal?)t.PricePaid, ct) ?? 0m;

        return new AdminStatsDto(
            totalRequests, totalUsers, totalEvents, totalSeats,
            available, reserved, confirmed, activeReservations,
            ticketsSold, revenue, blocked);
    }
}
