using StackExchange.Redis;
using TicketSystem.Application.Common.Interfaces;

namespace TicketSystem.Infrastructure.Caching;

public class RedisRequestCounter : IRequestCounter
{
    private const string TotalKey = "stats:requests:total";
    private const string BlockedKey = "stats:doublebooking:blocked";

    private readonly IConnectionMultiplexer _redis;

    public RedisRequestCounter(IConnectionMultiplexer redis) => _redis = redis;

    public Task<long> IncrementAsync(CancellationToken cancellationToken = default)
        => _redis.GetDatabase().StringIncrementAsync(TotalKey);

    public async Task<long> GetAsync(CancellationToken cancellationToken = default)
        => (long?)await _redis.GetDatabase().StringGetAsync(TotalKey) ?? 0L;

    public Task IncrementDoubleBookingBlockedAsync(CancellationToken cancellationToken = default)
        => _redis.GetDatabase().StringIncrementAsync(BlockedKey);

    public async Task<long> GetDoubleBookingBlockedAsync(CancellationToken cancellationToken = default)
        => (long?)await _redis.GetDatabase().StringGetAsync(BlockedKey) ?? 0L;
}
