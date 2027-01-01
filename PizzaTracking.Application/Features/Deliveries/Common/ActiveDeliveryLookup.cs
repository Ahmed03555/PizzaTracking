using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Domain.Enums;

namespace PizzaTracking.Application.Features.Deliveries.Common;

/// <summary>Driver → current delivery. Cached because every GPS ping (every 5 s) needs it.</summary>
public sealed record ActiveDeliveryInfo(Guid DeliveryId, Guid OrderId, DeliveryStatus Status);

internal static class ActiveDeliveryLookup
{
    /// <summary>
    /// Without the cache: 1,000 drivers × 1 ping / 5 s = 200 SQL queries per second just to
    /// find "which order is this driver delivering". With it: ~0 (invalidated on every state change).
    /// </summary>
    public static async Task<ActiveDeliveryInfo?> GetAsync(
        IApplicationDbContext db, ICacheService cache, Guid driverId, CancellationToken ct)
    {
        var cached = await cache.GetOrCreateAsync(
            CacheKeys.ActiveDelivery(driverId),
            async token =>
            {
                var info = await db.Deliveries
                    .AsNoTracking()
                    .Where(d => d.DriverId == driverId &&
                                (d.Status == DeliveryStatus.Assigned ||
                                 d.Status == DeliveryStatus.Accepted ||
                                 d.Status == DeliveryStatus.InTransit))
                    .Select(d => new ActiveDeliveryInfo(d.Id, d.OrderId, d.Status))
                    .FirstOrDefaultAsync(token);

                // Wrap in an array so "no active delivery" (null) can also be cached.
                return info is null ? Array.Empty<ActiveDeliveryInfo>() : new[] { info };
            },
            TimeSpan.FromMinutes(5),
            null, // no tags: removal by key is visible to every instance (L2)
            ct,
            useLocalCache: false);

        return cached.Length == 0 ? null : cached[0];
    }

    public static Task InvalidateAsync(ICacheService cache, Guid driverId, CancellationToken ct) =>
        cache.RemoveAsync(CacheKeys.ActiveDelivery(driverId), ct);
}
