using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Orders.Commands.AssignDriver;

/// <summary>
/// Creates the Delivery and marks the driver busy in ONE transaction.
/// Safety nets against races (docs §32): domain checks + unique index on Delivery.OrderId
/// + filtered unique index "one active delivery per driver" + Order RowVersion.
/// </summary>
internal sealed class AssignDriverCommandHandler(
    IApplicationDbContext db,
    IIdentityService identity,
    IRealtimeNotifier notifier,
    ICacheService cache,
    TimeProvider clock) : ICommandHandler<AssignDriverCommand>
{
    public async Task<Result> Handle(AssignDriverCommand request, CancellationToken cancellationToken)
    {
        var order = await db.Orders
            .Include(o => o.Delivery)
            .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);

        if (order is null)
            return OrderErrors.NotFound;
        if (order.Status != OrderStatus.Ready)
            return OrderErrors.NotReadyForDriver;
        if (order.Delivery is not null)
            return OrderErrors.AlreadyAssigned;

        var driver = await db.Drivers.FirstOrDefaultAsync(d => d.Id == request.DriverId, cancellationToken);
        if (driver is null)
            return DriverErrors.NotFound;

        var driverBusy = await db.Deliveries.AnyAsync(
            d => d.DriverId == driver.Id &&
                 (d.Status == DeliveryStatus.Assigned || d.Status == DeliveryStatus.Accepted || d.Status == DeliveryStatus.InTransit),
            cancellationToken);

        if (!driver.IsActive || !driver.IsAvailable || driverBusy)
            return DriverErrors.NotAvailable;

        db.Deliveries.Add(Delivery.Assign(order.Id, driver.Id, clock.GetUtcNow().UtcDateTime));
        driver.IsAvailable = false;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) // unique index hit → another admin was faster
        {
            return DriverErrors.NotAvailable;
        }

        // The driver's "active delivery" lookup is cached for GPS pings → refresh it.
        await cache.RemoveByTagAsync(CacheKeys.Tags.Driver(driver.Id), cancellationToken);

        var names = await identity.GetDisplayNamesAsync(new[] { driver.UserId }, cancellationToken);
        await notifier.DriverAssignedAsync(order.Id, driver.Id, names.GetValueOrDefault(driver.UserId, "Driver"), cancellationToken);

        return Result.Success();
    }
}
