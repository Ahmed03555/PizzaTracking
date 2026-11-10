using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Deliveries.Common;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Deliveries.Commands.StartDelivery;

/// <summary>Both aggregates change in ONE SaveChanges → one transaction.</summary>
internal sealed class StartDeliveryCommandHandler(
    IApplicationDbContext db,
    ICurrentUser user,
    ICacheService cache,
    IRealtimeNotifier notifier,
    TimeProvider clock) : ICommandHandler<StartDeliveryCommand>
{
    public async Task<Result> Handle(StartDeliveryCommand request, CancellationToken cancellationToken)
    {
        if (user.DriverId is not { } driverId)
            return DriverErrors.ProfileMissing;

        var delivery = await db.Deliveries
            .Include(d => d.Order)
            .FirstOrDefaultAsync(d => d.OrderId == request.OrderId && d.DriverId == driverId, cancellationToken);
        if (delivery is null)
            return DeliveryErrors.NotFound;

        var now = clock.GetUtcNow().UtcDateTime;

        var started = delivery.Start(now);
        if (started.IsFailure)
            return started;

        var orderChanged = delivery.Order.ChangeStatus(OrderStatus.OutForDelivery, now);
        if (orderChanged.IsFailure)
            return orderChanged;

        var saved = await db.SaveChangesWithConcurrencyAsync(OrderErrors.ConcurrencyConflict, cancellationToken);
        if (saved.IsFailure)
            return saved;

        await ActiveDeliveryLookup.InvalidateAsync(cache, driverId, cancellationToken);
        await notifier.OrderStatusChangedAsync(delivery.OrderId, OrderStatus.OutForDelivery, now, null, cancellationToken);
        return Result.Success();
    }
}
