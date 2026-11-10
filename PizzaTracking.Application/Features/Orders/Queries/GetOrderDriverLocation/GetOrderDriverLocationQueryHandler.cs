using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Orders.Common;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Orders.Queries.GetOrderDriverLocation;

/// <summary>Redis first (live point); falls back to the throttled copy in SQL if Redis was flushed.</summary>
internal sealed class GetOrderDriverLocationQueryHandler(
    IApplicationDbContext db,
    IDriverLocationStore locations,
    ICurrentUser user) : IQueryHandler<GetOrderDriverLocationQuery, DriverLocationDto>
{
    public async Task<Result<DriverLocationDto>> Handle(GetOrderDriverLocationQuery request, CancellationToken cancellationToken)
    {
        // Parallel: authorization data from SQL + live point from Redis.
        var orderTask = db.Orders
            .AsNoTracking()
            .Where(o => o.Id == request.OrderId)
            .Select(o => new
            {
                o.CustomerId,
                o.Status,
                DriverId = o.Delivery != null ? o.Delivery.DriverId : (Guid?)null,
                LastLatitude = o.Delivery != null ? o.Delivery.LastLatitude : null,
                LastLongitude = o.Delivery != null ? o.Delivery.LastLongitude : null,
                LastLocationAt = o.Delivery != null ? o.Delivery.LastLocationAt : null
            })
            .FirstOrDefaultAsync(cancellationToken);
        var liveTask = locations.GetAsync(request.OrderId, cancellationToken);

        await Task.WhenAll(orderTask, liveTask);
        var order = await orderTask;

        if (order is null || !OrderAccess.CanView(user, order.CustomerId, order.DriverId))
            return OrderErrors.NotFound;

        if (order.Status != OrderStatus.OutForDelivery)
            return DeliveryErrors.LocationUnavailable;

        var live = await liveTask;
        if (live is not null)
            return new DriverLocationDto(live.Latitude, live.Longitude, live.RecordedAt);

        if (order is { LastLatitude: { } lat, LastLongitude: { } lng, LastLocationAt: { } at })
            return new DriverLocationDto(lat, lng, at);

        return DeliveryErrors.LocationUnavailable;
    }
}
