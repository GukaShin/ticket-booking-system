using StackExchange.Redis;
using TicketSystem.Application.Common.Interfaces;

namespace TicketSystem.Infrastructure.Caching;

public class RedisDistributedLock : IDistributedLock
{
    private readonly IConnectionMultiplexer _redis;

    public RedisDistributedLock(IConnectionMultiplexer redis) => _redis = redis;

    public async Task<IAsyncDisposable?> AcquireAsync(string key, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        var db = _redis.GetDatabase();
        var token = Guid.NewGuid().ToString("N");

        // Atomic SET NX PX: only one caller acquires the lock for the TTL window.
        var acquired = await db.StringSetAsync(key, token, ttl, When.NotExists);
        if (!acquired)
            return null;

        return new LockHandle(db, key, token);
    }

    private sealed class LockHandle : IAsyncDisposable
    {
        // Release only if we still own the lock (compare token), avoiding releasing someone else's lock.
        private const string ReleaseScript =
            "if redis.call('get', KEYS[1]) == ARGV[1] then return redis.call('del', KEYS[1]) else return 0 end";

        private readonly IDatabase _db;
        private readonly string _key;
        private readonly string _token;

        public LockHandle(IDatabase db, string key, string token)
        {
            _db = db;
            _key = key;
            _token = token;
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                await _db.ScriptEvaluateAsync(ReleaseScript, new RedisKey[] { _key }, new RedisValue[] { _token });
            }
            catch
            {
                // Lock will expire via TTL regardless.
            }
        }
    }
}
