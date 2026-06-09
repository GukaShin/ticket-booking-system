namespace TicketSystem.Application.Common.Interfaces;

public interface IDistributedLock
{
    /// <summary>
    /// Tries to acquire a distributed lock for the given key. Returns a disposable handle on success,
    /// or null if the lock is already held by someone else.
    /// </summary>
    Task<IAsyncDisposable?> AcquireAsync(string key, TimeSpan ttl, CancellationToken cancellationToken = default);
}
