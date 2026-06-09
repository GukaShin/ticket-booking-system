using TicketSystem.Domain.Enums;

namespace TicketSystem.Application.DTOs;

public record CreatePaymentRequest(Guid ReservationId);

public record PaymentResponse(
    Guid PaymentId,
    Guid ReservationId,
    PaymentStatus Status,
    string Message);
