using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TicketSystem.Application.Common.Interfaces;
using TicketSystem.Application.Common.Settings;
using TicketSystem.Application.DTOs;
using TicketSystem.Domain.Enums;

namespace TicketSystem.Infrastructure.Background;

/// <summary>
/// Periodically releases reservations whose 2-minute hold has expired, returning seats to Available
/// and broadcasting the change to connected clients.
/// </summary>
public class ReservationSweeper : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ReservationOptions _options;
    private readonly ILogger<ReservationSweeper> _logger;

    public ReservationSweeper(
        IServiceScopeFactory scopeFactory,
        IOptions<ReservationOptions> options,
        ILogger<ReservationSweeper> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, _options.SweepIntervalSeconds));
        _logger.LogInformation("Reservation sweeper started (interval {Interval}s)", interval.TotalSeconds);

        using var timer = new PeriodicTimer(interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await SweepAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Reservation sweep failed");
            }
        }
    }

    private async Task SweepAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var seats = scope.ServiceProvider.GetRequiredService<ISeatRepository>();
        var notifier = scope.ServiceProvider.GetRequiredService<ISeatNotifier>();
        var cache = scope.ServiceProvider.GetRequiredService<ICacheService>();

        var released = await seats.ReleaseExpiredAsync(DateTimeOffset.UtcNow, ct);
        if (released.Count == 0)
            return;

        await cache.RemoveAsync("events:list", ct);
        foreach (var seat in released)
            await notifier.SeatUpdatedAsync(new SeatUpdate(seat.EventId, seat.SeatId, SeatStatus.Available, null), ct);

        _logger.LogInformation("Released {Count} expired reservation(s)", released.Count);
    }
}
