namespace TicketSystem.Application.Common.Interfaces;

public interface IRequestCounter
{
    Task<long> IncrementAsync(CancellationToken cancellationToken = default);
    Task<long> GetAsync(CancellationToken cancellationToken = default);
    Task IncrementDoubleBookingBlockedAsync(CancellationToken cancellationToken = default);
    Task<long> GetDoubleBookingBlockedAsync(CancellationToken cancellationToken = default);
}
