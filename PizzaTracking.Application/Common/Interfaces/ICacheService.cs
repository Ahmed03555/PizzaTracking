namespace PizzaTracking.Application.Common.Interfaces;

/// <summary>
/// Cache-aside abstraction (implemented with .NET 9 HybridCache: L1 in-memory + L2 Redis).
/// Handlers depend on this, not on StackExchange.Redis → easy to fake in tests.
/// </summary>
public interface ICacheService
{
    /// <summary>
    /// Returns the cached value or runs <paramref name="factory"/> ONCE (stampede protection:
    /// 1,000 concurrent misses = 1 database query).
    /// </summary>
    Task<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? expiration = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default,
        bool useLocalCache = true);

    Task RemoveAsync(string key, CancellationToken cancellationToken = default);

    Task RemoveByTagAsync(string tag, CancellationToken cancellationToken = default);
}
