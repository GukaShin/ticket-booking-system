using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketSystem.Application.Common.Exceptions;
using TicketSystem.Application.Common.Interfaces;
using TicketSystem.Application.DTOs;
using TicketSystem.Application.Services;

namespace TicketSystem.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/payments")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _payments;
    private readonly ICurrentUser _currentUser;

    public PaymentsController(IPaymentService payments, ICurrentUser currentUser)
    {
        _payments = payments;
        _currentUser = currentUser;
    }

    [HttpPost]
    public async Task<ActionResult<PaymentResponse>> Pay(CreatePaymentRequest request, CancellationToken ct)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedException("Not authenticated.");
        return Ok(await _payments.CreatePaymentAsync(request.ReservationId, userId, ct));
    }
}
