using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using PizzaTracking.Application.Common.Interfaces;

namespace PizzaTracking.Infrastructure.Caching;

/// <summary>
/// Latest driver location per order, key "order:{id}:latest-location" (docs §15.4).
/// Backed by IDistributedCache → Redis in production (shared by every instance),
/// in-memory when Redis is not configured (local dev).
/// Overwritten on every ping; expires automatically after 2 h.
/// </summary>
internal sealed class DistributedDriverLocationStore(IDistributedCache cache) : IDriverLocationStore
{
    private static readonly DistributedCacheEntryOptions EntryOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(2)
    };

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<DriverLocation?> GetAsync(Guid orderId, CancellationToken ct = default)
    {
        var bytes = await cache.GetAsync(Key(orderId), ct);
        return bytes is null ? null : JsonSerializer.Deserialize<DriverLocation>(bytes, JsonOptions);
    }

    public Task SetAsync(Guid orderId, DriverLocation location, CancellationToken ct = default) =>
        cache.SetAsync(Key(orderId), JsonSerializer.SerializeToUtf8Bytes(location, JsonOptions), EntryOptions, ct);

    public Task RemoveAsync(Guid orderId, CancellationToken ct = default) =>
        cache.RemoveAsync(Key(orderId), ct);

    private static string Key(Guid orderId) => $"order:{orderId}:latest-location";
}
