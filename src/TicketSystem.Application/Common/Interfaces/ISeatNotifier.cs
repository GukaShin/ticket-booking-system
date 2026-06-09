using TicketSystem.Application.DTOs;

namespace TicketSystem.Application.Common.Interfaces;

/// <summary>
/// Broadcasts seat state changes to connected clients (implemented over SignalR with a Redis backplane).
/// </summary>
public interface ISeatNotifier
{
    Task SeatUpdatedAsync(SeatUpdate update, CancellationToken cancellationToken = default);
}
