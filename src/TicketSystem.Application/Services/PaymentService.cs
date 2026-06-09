using Microsoft.EntityFrameworkCore;
using TicketSystem.Application.Common.Exceptions;
using TicketSystem.Application.Common.Interfaces;
using TicketSystem.Application.DTOs;
using TicketSystem.Application.Messaging;
using TicketSystem.Domain.Entities;
using TicketSystem.Domain.Enums;

namespace TicketSystem.Application.Services;

public interface IPaymentService
{
    Task<PaymentResponse> CreatePaymentAsync(Guid reservationId, Guid userId, CancellationToken ct = default);
}

public class PaymentService : IPaymentService
{
    private readonly IApplicationDbContext _db;
    private readonly IMessageBus _bus;

    public PaymentService(IApplicationDbContext db, IMessageBus bus)
    {
        _db = db;
        _bus = bus;
    }

    public async Task<PaymentResponse> CreatePaymentAsync(Guid reservationId, Guid userId, CancellationToken ct = default)
    {
        var reservation = await _db.Reservations
            .Include(r => r.Seat)
            .FirstOrDefaultAsync(r => r.Id == reservationId, ct)
            ?? throw new NotFoundException("Reservation not found.");

        if (reservation.UserId != userId)
            throw new UnauthorizedException("This reservation does not belong to you.");

        if (reservation.Status != ReservationStatus.Active)
            throw new ConflictException($"Reservation is {reservation.Status} and can no longer be paid.");

        if (reservation.ExpiresAt < DateTimeOffset.UtcNow)
            throw new ConflictException("Reservation has expired.");

        var amount = reservation.Seat!.Price;

        var payment = new Payment
        {
            ReservationId = reservation.Id,
            Amount = amount,
            Status = PaymentStatus.Pending
        };
        _db.Payments.Add(payment);
        await _db.SaveChangesAsync(ct);

        await _bus.PublishAsync(new PaymentRequested(
            payment.Id,
            reservation.Id,
            reservation.SeatId,
            reservation.EventId,
            userId,
            amount), ct);

        return new PaymentResponse(payment.Id, reservation.Id, PaymentStatus.Pending,
            "Payment is being processed. The seat will be confirmed shortly.");
    }
}
