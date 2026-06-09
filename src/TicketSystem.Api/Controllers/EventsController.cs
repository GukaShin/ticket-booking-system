using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketSystem.Application.DTOs;
using TicketSystem.Application.Services;
using TicketSystem.Domain.Enums;

namespace TicketSystem.Api.Controllers;

[ApiController]
[Route("api/events")]
public class EventsController : ControllerBase
{
    private readonly IEventService _events;

    public EventsController(IEventService events) => _events = events;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EventDto>>> GetEvents(CancellationToken ct)
        => Ok(await _events.GetEventsAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EventDetailDto>> GetEvent(Guid id, CancellationToken ct)
        => Ok(await _events.GetEventAsync(id, ct));

    [HttpGet("{id:guid}/seats")]
    public async Task<ActionResult<IReadOnlyList<SeatDto>>> GetSeatMap(Guid id, CancellationToken ct)
        => Ok(await _events.GetSeatMapAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<ActionResult> Create(CreateEventRequest request, CancellationToken ct)
    {
        var id = await _events.CreateEventAsync(request, ct);
        return CreatedAtAction(nameof(GetEvent), new { id }, new { id });
    }
}
