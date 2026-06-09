using Microsoft.EntityFrameworkCore;
using TicketSystem.Application.Common.Exceptions;
using TicketSystem.Application.Common.Interfaces;
using TicketSystem.Application.DTOs;
using TicketSystem.Domain.Entities;
using TicketSystem.Domain.Enums;

namespace TicketSystem.Application.Services;

public interface IEventService
{
    Task<IReadOnlyList<EventDto>> GetEventsAsync(CancellationToken ct = default);
    Task<EventDetailDto> GetEventAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<SeatDto>> GetSeatMapAsync(Guid eventId, CancellationToken ct = default);
    Task<Guid> CreateEventAsync(CreateEventRequest request, CancellationToken ct = default);
}

public class EventService : IEventService
{
    private readonly IApplicationDbContext _db;
    private readonly ICacheService _cache;

    private static readonly TimeSpan EventsTtl = TimeSpan.FromSeconds(30);

    public EventService(IApplicationDbContext db, ICacheService cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<IReadOnlyList<EventDto>> GetEventsAsync(CancellationToken ct = default)
    {
        const string cacheKey = "events:list";
        var cached = await _cache.GetAsync<List<EventDto>>(cacheKey, ct);
        if (cached is not null)
            return cached;

        var events = await _db.Events
            .AsNoTracking()
            .OrderBy(e => e.StartsAt)
            .Select(e => new EventDto(
                e.Id, e.Name, e.Description, e.Venue, e.ImageUrl, e.StartsAt,
                e.Seats.Count,
                e.Seats.Count(s => s.Status == SeatStatus.Available)))
            .ToListAsync(ct);

        await _cache.SetAsync(cacheKey, events, EventsTtl, ct);
        return events;
    }

    public async Task<EventDetailDto> GetEventAsync(Guid id, CancellationToken ct = default)
    {
        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("Event not found.");

        var seats = await GetSeatMapAsync(id, ct);

        return new EventDetailDto(ev.Id, ev.Name, ev.Description, ev.Venue, ev.ImageUrl, ev.StartsAt, seats);
    }

    public async Task<IReadOnlyList<SeatDto>> GetSeatMapAsync(Guid eventId, CancellationToken ct = default)
    {
        return await _db.Seats
            .AsNoTracking()
            .Where(s => s.EventId == eventId)
            .OrderBy(s => s.Section).ThenBy(s => s.Row).ThenBy(s => s.Number)
            .Select(s => new SeatDto(s.Id, s.Section, s.Row, s.Number, s.Price, s.Status, s.ReservedUntil))
            .ToListAsync(ct);
    }

    public async Task<Guid> CreateEventAsync(CreateEventRequest request, CancellationToken ct = default)
    {
        var ev = new Event
        {
            Name = request.Name,
            Description = request.Description,
            Venue = request.Venue,
            ImageUrl = request.ImageUrl,
            StartsAt = request.StartsAt
        };

        for (var s = 1; s <= Math.Max(1, request.Sections); s++)
        {
            var section = $"S{s}";
            for (var r = 1; r <= Math.Max(1, request.RowsPerSection); r++)
            {
                var row = ((char)('A' + (r - 1))).ToString();
                for (var n = 1; n <= Math.Max(1, request.SeatsPerRow); n++)
                {
                    ev.Seats.Add(new Seat
                    {
                        Section = section,
                        Row = row,
                        Number = n,
                        Price = request.BasePrice + (s - 1) * 10m,
                        Status = SeatStatus.Available
                    });
                }
            }
        }

        _db.Events.Add(ev);
        await _db.SaveChangesAsync(ct);
        await _cache.RemoveAsync("events:list", ct);
        return ev.Id;
    }
}
