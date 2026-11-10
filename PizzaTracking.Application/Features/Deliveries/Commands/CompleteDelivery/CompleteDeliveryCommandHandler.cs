using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Deliveries.Common;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Deliveries.Commands.CompleteDelivery;

/// <summary>
/// Delivery Completed + Order Delivered + Driver available + final location persisted,
/// all in ONE transaction; then the live Redis point is removed and everyone is notified.
/// </summary>
internal sealed class CompleteDeliveryCommandHandler(
    IApplicationDbContext db,
    ICurrentUser user,
    ICacheService cache,
    IDriverLocationStore locations,
    IRealtimeNotifier notifier,
    TimeProvider clock) : ICommandHandler<CompleteDeliveryCommand>
{
    public async Task<Result> Handle(CompleteDeliveryCommand request, CancellationToken cancellationToken)
    {
        if (user.DriverId is not { } driverId)
            return DriverErrors.ProfileMissing;

        var delivery = await db.Deliveries
            .Include(d => d.Order)
            .Include(d => d.Driver)
            .FirstOrDefaultAsync(d => d.OrderId == request.OrderId && d.DriverId == driverId, cancellationToken);
        if (delivery is null)
            return DeliveryErrors.NotFound;

        var now = clock.GetUtcNow().UtcDateTime;

        var completed = delivery.Complete(now);
        if (completed.IsFailure)
            return completed;

        var orderChanged = delivery.Order.ChangeStatus(OrderStatus.Delivered, now);
        if (orderChanged.IsFailure)
            return orderChanged;

        delivery.Driver.IsAvailable = true;

        // Keep the last known point in SQL (Redis is only a cache).
        if (await locations.GetAsync(delivery.OrderId, cancellationToken) is { } last)
            delivery.SnapshotLocation(last.Latitude, last.Longitude, last.RecordedAt);

        var saved = await db.SaveChangesWithConcurrencyAsync(OrderErrors.ConcurrencyConflict, cancellationToken);
        if (saved.IsFailure)
            return saved;

        await locations.RemoveAsync(delivery.OrderId, cancellationToken);
        await ActiveDeliveryLookup.InvalidateAsync(cache, driverId, cancellationToken);
        await notifier.OrderStatusChangedAsync(delivery.OrderId, OrderStatus.Delivered, now, null, cancellationToken);

        return Result.Success();
    }
}
