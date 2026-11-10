using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PizzaTracking.Application.Common.Diagnostics;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Deliveries.Common;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Deliveries.Commands.UpdateDriverLocation;

/// <summary>
/// The hottest write path in the system. Avoids the database on almost every call (docs §15.4):
/// 1. Active delivery comes from cache (no SQL).
/// 2. Latest point is overwritten in Redis (no SQL).
/// 3. A copy is persisted to SQL at most every 30 s - in a BACKGROUND job.
/// 4. Stale / out-of-order points are rejected.
/// </summary>
internal sealed class UpdateDriverLocationCommandHandler(
    IApplicationDbContext db,
    ICurrentUser user,
    ICacheService cache,
    IDriverLocationStore locations,
    IRealtimeNotifier notifier,
    IBackgroundTaskQueue jobs,
    TimeProvider clock) : ICommandHandler<UpdateDriverLocationCommand>
{
    private static readonly TimeSpan PersistInterval = TimeSpan.FromSeconds(30);

    public async Task<Result> Handle(UpdateDriverLocationCommand request, CancellationToken cancellationToken)
    {
        if (user.DriverId is not { } driverId)
            return DriverErrors.ProfileMissing;

        var active = await ActiveDeliveryLookup.GetAsync(db, cache, driverId, cancellationToken);
        if (active is null || active.Status is not (DeliveryStatus.Accepted or DeliveryStatus.InTransit))
            return DeliveryErrors.NoActiveDelivery;

        var recordedAt = request.RecordedAt.ToUniversalTime();
        var previous = await locations.GetAsync(active.OrderId, cancellationToken);
        if (previous is not null && recordedAt <= previous.RecordedAt)
            return DeliveryErrors.StaleLocation;

        var now = clock.GetUtcNow().UtcDateTime;
        var shouldPersist = previous?.PersistedAt is null || now - previous.PersistedAt.Value >= PersistInterval;

        await locations.SetAsync(
            active.OrderId,
            new DriverLocation(request.Latitude, request.Longitude, recordedAt, shouldPersist ? now : previous!.PersistedAt),
            cancellationToken);

        ApplicationDiagnostics.LocationUpdates.Add(1);

        // Push to the customer's map immediately.
        await notifier.DriverLocationUpdatedAsync(active.OrderId, request.Latitude, request.Longitude, recordedAt, cancellationToken);

        if (shouldPersist)
            await QueuePersistAsync(active.DeliveryId, request.Latitude, request.Longitude, recordedAt, cancellationToken);

        return Result.Success();
    }

    private ValueTask QueuePersistAsync(Guid deliveryId, double lat, double lng, DateTime at, CancellationToken ct) =>
        jobs.QueueAsync($"persist-location:{deliveryId}", async (services, token) =>
        {
            // Single UPDATE, guarded against out-of-order writes.
            await services.GetRequiredService<IApplicationDbContext>().Deliveries
                .Where(d => d.Id == deliveryId && (d.LastLocationAt == null || d.LastLocationAt < at))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(d => d.LastLatitude, (double?)lat)
                    .SetProperty(d => d.LastLongitude, (double?)lng)
                    .SetProperty(d => d.LastLocationAt, (DateTime?)at), token);
        }, ct);
}
