using Microsoft.AspNetCore.SignalR;
using TicketSystem.Application.Common.Interfaces;
using TicketSystem.Application.DTOs;

namespace TicketSystem.Infrastructure.Realtime;

/// <summary>
/// Broadcasts seat updates via SignalR. With the Redis backplane configured, this works from both
/// the API and the Worker process - messages reach clients connected to any instance.
/// </summary>
public class SeatNotifier : ISeatNotifier
{
    public const string SeatUpdatedEvent = "SeatUpdated";

    private readonly IHubContext<SeatHub> _hub;

    public SeatNotifier(IHubContext<SeatHub> hub) => _hub = hub;

    public Task SeatUpdatedAsync(SeatUpdate update, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(SeatHub.GroupName(update.EventId)).SendAsync(SeatUpdatedEvent, update, cancellationToken);
}
