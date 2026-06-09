using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketSystem.Application.Common.Exceptions;
using TicketSystem.Application.Common.Interfaces;
using TicketSystem.Application.DTOs;
using TicketSystem.Application.Services;

namespace TicketSystem.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class ReservationsController : ControllerBase
{
    private readonly IReservationService _reservations;
    private readonly ICurrentUser _currentUser;

    public ReservationsController(IReservationService reservations, ICurrentUser currentUser)
    {
        _reservations = reservations;
        _currentUser = currentUser;
    }

    [HttpPost("seats/{seatId:guid}/reserve")]
    public async Task<ActionResult<ReserveSeatResponse>> Reserve(Guid seatId, CancellationToken ct)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedException("Not authenticated.");
        return Ok(await _reservations.ReserveSeatAsync(seatId, userId, ct));
    }

    [HttpGet("reservations/me")]
    public async Task<ActionResult<IReadOnlyList<ReservationDto>>> MyReservations(CancellationToken ct)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedException("Not authenticated.");
        return Ok(await _reservations.GetMyReservationsAsync(userId, ct));
    }
}
