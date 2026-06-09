using Microsoft.AspNetCore.SignalR;

namespace TicketSystem.Infrastructure.Realtime;

/// <summary>
/// Clients viewing an event's seat map join the event group to receive live seat updates.
/// </summary>
public class SeatHub : Hub
{
    public static string GroupName(Guid eventId) => $"event-{eventId}";

    public Task JoinEvent(Guid eventId)
        => Groups.AddToGroupAsync(Context.ConnectionId, GroupName(eventId));

    public Task LeaveEvent(Guid eventId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(eventId));
}
