using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Orders.Common;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Orders.Queries.GetOrderById;

/// <summary>
/// Two INDEPENDENT reads run in PARALLEL: the SQL query and the Redis lookup of the
/// latest driver location. Total latency = max(sql, redis) instead of sql + redis.
/// </summary>
internal sealed class GetOrderByIdQueryHandler(
    IApplicationDbContext db,
    IDriverLocationStore locations,
    IIdentityService identity,
    ICurrentUser user) : IQueryHandler<GetOrderByIdQuery, OrderDetailsDto>
{
    public async Task<Result<OrderDetailsDto>> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
    {
        // Single SQL statement: order + items + delivery/driver columns (projection, no tracking, no N+1).
        var orderTask = db.Orders
            .AsNoTracking()
            .Where(o => o.Id == request.OrderId)
            .Select(o => new
            {
                o.Id,
                o.OrderNumber,
                o.Status,
                o.TotalAmount,
                o.DeliveryAddress,
                o.DeliveryLatitude,
                o.DeliveryLongitude,
                o.Notes,
                o.CancelledReason,
                o.CustomerId,
                Timeline = new OrderTimelineDto(
                    o.CreatedAt, o.ConfirmedAt, o.PreparingAt, o.ReadyAt,
                    o.OutForDeliveryAt, o.DeliveredAt, o.CancelledAt),
                Items = o.OrderItems
                    .Select(i => new OrderItemDto(i.PizzaId, i.PizzaNameSnapshot, i.UnitPrice, i.Quantity, i.LineTotal))
                    .ToList(),
                DriverId = o.Delivery != null ? o.Delivery.DriverId : (Guid?)null,
                DriverUserId = o.Delivery != null ? o.Delivery.Driver.UserId : (Guid?)null,
                DeliveryStatus = o.Delivery != null ? o.Delivery.Status : (DeliveryStatus?)null,
                LastLatitude = o.Delivery != null ? o.Delivery.LastLatitude : null,
                LastLongitude = o.Delivery != null ? o.Delivery.LastLongitude : null,
                LastLocationAt = o.Delivery != null ? o.Delivery.LastLocationAt : null
            })
            .FirstOrDefaultAsync(cancellationToken);

        var locationTask = locations.GetAsync(request.OrderId, cancellationToken);

        await Task.WhenAll(orderTask, locationTask);

        var order = await orderTask;
        if (order is null || !OrderAccess.CanView(user, order.CustomerId, order.DriverId))
            return OrderErrors.NotFound; // 404, not 403: never reveal other people's orders

        OrderDriverDto? driver = null;
        if (order.DriverId is { } driverId && order.DriverUserId is { } driverUserId)
        {
            var names = await identity.GetDisplayNamesAsync(new[] { driverUserId }, cancellationToken);
            driver = new OrderDriverDto(driverId, names.GetValueOrDefault(driverUserId), order.DeliveryStatus!.Value);
        }

        // Location is visible only while the order is on the way (docs §42.5).
        DriverLocationDto? location = null;
        if (order.Status == OrderStatus.OutForDelivery)
        {
            var live = await locationTask;
            location = live is not null
                ? new DriverLocationDto(live.Latitude, live.Longitude, live.RecordedAt)
                : order is { LastLatitude: { } lat, LastLongitude: { } lng, LastLocationAt: { } at }
                    ? new DriverLocationDto(lat, lng, at)
                    : null;
        }

        return new OrderDetailsDto(
            order.Id, order.OrderNumber, order.Status, order.TotalAmount, order.DeliveryAddress,
            order.DeliveryLatitude, order.DeliveryLongitude, order.Notes, order.CancelledReason,
            order.Timeline, order.Items, driver, location);
    }
}
