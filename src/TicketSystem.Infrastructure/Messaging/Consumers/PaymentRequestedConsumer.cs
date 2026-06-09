using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TicketSystem.Application.Common.Interfaces;
using TicketSystem.Application.Common.Metrics;
using TicketSystem.Application.Common.Settings;
using TicketSystem.Application.DTOs;
using TicketSystem.Application.Messaging;
using TicketSystem.Domain.Entities;
using TicketSystem.Domain.Enums;
using TicketSystem.Infrastructure.Persistence;

namespace TicketSystem.Infrastructure.Messaging.Consumers;

/// <summary>
/// Simulates a payment gateway. On success the seat is atomically confirmed and a ticket is issued;
/// on failure the seat is released. Either way clients are notified in real time.
/// </summary>
public class PaymentRequestedConsumer : IConsumer<PaymentRequested>
{
    private readonly ApplicationDbContext _db;
    private readonly ISeatRepository _seats;
    private readonly ISeatNotifier _notifier;
    private readonly ICacheService _cache;
    private readonly AppMetrics _metrics;
    private readonly PaymentOptions _options;
    private readonly ILogger<PaymentRequestedConsumer> _logger;

    public PaymentRequestedConsumer(
        ApplicationDbContext db,
        ISeatRepository seats,
        ISeatNotifier notifier,
        ICacheService cache,
        AppMetrics metrics,
        IOptions<PaymentOptions> options,
        ILogger<PaymentRequestedConsumer> logger)
    {
        _db = db;
        _seats = seats;
        _notifier = notifier;
        _cache = cache;
        _metrics = metrics;
        _options = options.Value;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentRequested> context)
    {
        var msg = context.Message;
        var ct = context.CancellationToken;

        var payment = await _db.Payments.FirstOrDefaultAsync(p => p.Id == msg.PaymentId, ct);
        if (payment is null)
        {
            _logger.LogWarning("Payment {PaymentId} not found", msg.PaymentId);
            return;
        }

        if (payment.Status != PaymentStatus.Pending)
            return; // idempotent: already processed

        var reservation = await _db.Reservations.FirstOrDefaultAsync(r => r.Id == msg.ReservationId, ct);

        // Simulate gateway latency.
        var delay = Random.Shared.Next(_options.MinDelayMs, _options.MaxDelayMs);
        await Task.Delay(delay, ct);

        var gatewayApproved = Random.Shared.NextDouble() < _options.SuccessRate;
        var stillValid = reservation is { Status: ReservationStatus.Active } && reservation.ExpiresAt > DateTimeOffset.UtcNow;

        if (gatewayApproved && stillValid && await _seats.TryConfirmAsync(msg.SeatId, msg.UserId, ct))
        {
            payment.Status = PaymentStatus.Succeeded;
            payment.ProcessedAt = DateTimeOffset.UtcNow;
            reservation!.Status = ReservationStatus.Confirmed;

            _db.Tickets.Add(new Ticket
            {
                SeatId = msg.SeatId,
                EventId = msg.EventId,
                UserId = msg.UserId,
                ReservationId = msg.ReservationId,
                PricePaid = msg.Amount
            });

            await _db.SaveChangesAsync(ct);
            await _cache.RemoveAsync("events:list", ct);
            await _notifier.SeatUpdatedAsync(new SeatUpdate(msg.EventId, msg.SeatId, SeatStatus.Confirmed, null), ct);
            await context.Publish(new PaymentSucceeded(msg.PaymentId, msg.ReservationId, msg.SeatId, msg.EventId, msg.UserId), ct);
            _metrics.PaymentSucceeded();

            _logger.LogInformation("Payment {PaymentId} succeeded; seat {SeatId} confirmed", msg.PaymentId, msg.SeatId);
            return;
        }

        // Failure path: release the seat if we still hold it.
        var reason = !stillValid ? "Reservation expired" : !gatewayApproved ? "Gateway declined" : "Seat no longer reservable";
        payment.Status = PaymentStatus.Failed;
        payment.ProcessedAt = DateTimeOffset.UtcNow;
        payment.FailureReason = reason;

        if (reservation is { Status: ReservationStatus.Active })
            reservation.Status = ReservationStatus.Cancelled;

        var released = await _seats.ReleaseAsync(msg.SeatId, ct);
        await _db.SaveChangesAsync(ct);

        if (released)
        {
            await _cache.RemoveAsync("events:list", ct);
            await _notifier.SeatUpdatedAsync(new SeatUpdate(msg.EventId, msg.SeatId, SeatStatus.Available, null), ct);
        }

        await context.Publish(new PaymentFailed(msg.PaymentId, msg.ReservationId, msg.SeatId, msg.EventId, reason), ct);
        _metrics.PaymentFailed();
        _logger.LogInformation("Payment {PaymentId} failed ({Reason}); seat {SeatId} released={Released}", msg.PaymentId, reason, msg.SeatId, released);
    }
}
