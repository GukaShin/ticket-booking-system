using System.Diagnostics.Metrics;

namespace TicketSystem.Application.Common.Metrics;

/// <summary>
/// Custom application metrics, collected by OpenTelemetry (meter name = "TicketSystem").
/// </summary>
public class AppMetrics
{
    public const string MeterName = "TicketSystem";

    private readonly Counter<long> _reservations;
    private readonly Counter<long> _doubleBookingBlocked;
    private readonly Counter<long> _paymentsSucceeded;
    private readonly Counter<long> _paymentsFailed;

    public AppMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);
        _reservations = meter.CreateCounter<long>("ticket.reservations", description: "Seats successfully reserved");
        _doubleBookingBlocked = meter.CreateCounter<long>("ticket.double_booking_blocked", description: "Double-booking attempts blocked");
        _paymentsSucceeded = meter.CreateCounter<long>("ticket.payments.succeeded", description: "Payments that succeeded");
        _paymentsFailed = meter.CreateCounter<long>("ticket.payments.failed", description: "Payments that failed");
    }

    public void ReservationMade() => _reservations.Add(1);
    public void DoubleBookingBlocked() => _doubleBookingBlocked.Add(1);
    public void PaymentSucceeded() => _paymentsSucceeded.Add(1);
    public void PaymentFailed() => _paymentsFailed.Add(1);
}
