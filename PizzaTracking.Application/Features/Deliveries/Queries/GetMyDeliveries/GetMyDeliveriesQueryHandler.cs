using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Deliveries.Queries.GetMyDeliveries;

/// <summary>
/// One SQL query for deliveries + orders + items (projection, max 20 rows),
/// then ONE batched name lookup → 2 queries total, no N+1.
/// </summary>
internal sealed class GetMyDeliveriesQueryHandler(IApplicationDbContext db, ICurrentUser user, IIdentityService identity)
    : IQueryHandler<GetMyDeliveriesQuery, IReadOnlyList<DriverDeliveryDto>>
{
    public async Task<Result<IReadOnlyList<DriverDeliveryDto>>> Handle(GetMyDeliveriesQuery request, CancellationToken cancellationToken)
    {
        if (user.DriverId is not { } driverId)
            return DriverErrors.ProfileMissing;

        var deliveries = await db.Deliveries
            .AsNoTracking()
            .Where(d => d.DriverId == driverId)
            .OrderBy(d => d.CompletedAt != null) // active first
            .ThenByDescending(d => d.AssignedAt)
            .Take(20)
            .Select(d => new DriverDeliveryDto(
                d.Id,
                d.OrderId,
                d.Order.OrderNumber,
                d.Order.Status,
                d.Status,
                d.Order.DeliveryAddress,
                d.Order.DeliveryLatitude,
                d.Order.DeliveryLongitude,
                d.Order.Notes,
                d.Order.TotalAmount,
                d.AssignedAt,
                d.Order.CustomerId,
                null,
                d.Order.OrderItems.Select(i => new DriverDeliveryItemDto(i.PizzaNameSnapshot, i.Quantity)).ToList()))
            .ToListAsync(cancellationToken);

        if (deliveries.Count == 0)
            return Result.Success<IReadOnlyList<DriverDeliveryDto>>(deliveries);

        var names = await identity.GetDisplayNamesAsync(
            deliveries.Select(d => d.CustomerId).Distinct().ToArray(), cancellationToken);

        IReadOnlyList<DriverDeliveryDto> withNames = deliveries
            .Select(d => d with { CustomerName = names.GetValueOrDefault(d.CustomerId) })
            .ToList();

        return Result.Success(withNames);
    }
}
