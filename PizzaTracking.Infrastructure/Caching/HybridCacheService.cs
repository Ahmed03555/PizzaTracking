using Microsoft.Extensions.Caching.Hybrid;
using PizzaTracking.Application.Common.Interfaces;

namespace PizzaTracking.Infrastructure.Caching;

/// <summary>
/// ICacheService on top of .NET 9 HybridCache:
/// - L1 = in-process memory (nanoseconds), L2 = Redis shared by ALL app instances behind the load balancer.
/// - Stampede protection: concurrent misses for the same key run the factory once.
/// - Tags: RemoveByTagAsync("pizzas") drops every menu page at once.
/// L1 lives at most 1 minute, so another instance can never serve stale data for long after an invalidation.
/// </summary>
internal sealed class HybridCacheService(HybridCache cache) : ICacheService
{
    private static readonly TimeSpan MaxLocalExpiration = TimeSpan.FromMinutes(1);

    public async Task<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? expiration = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default,
        bool useLocalCache = true)
    {
        var options = expiration is { } ttl
            ? new HybridCacheEntryOptions
            {
                Expiration = ttl,
                LocalCacheExpiration = ttl < MaxLocalExpiration ? ttl : MaxLocalExpiration
            }
            : null;

        if (!useLocalCache)
        {
            // HybridCache has no backplane: another instance can't clear our memory copy.
            options = new HybridCacheEntryOptions
            {
                Expiration = expiration,
                Flags = HybridCacheEntryFlags.DisableLocalCache
            };
        }

        // "state" overload → no closure allocation for the factory wrapper.
        return await cache.GetOrCreateAsync<Func<CancellationToken, Task<T>>, T>(
            key,
            factory,
            static async (f, ct) => await f(ct),
            options,
            tags,
            cancellationToken);
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default) =>
        cache.RemoveAsync(key, cancellationToken).AsTask();

    public Task RemoveByTagAsync(string tag, CancellationToken cancellationToken = default) =>
        cache.RemoveByTagAsync(tag, cancellationToken).AsTask();
}
