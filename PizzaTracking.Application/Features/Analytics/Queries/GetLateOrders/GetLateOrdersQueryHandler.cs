using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;
using PizzaTracking.Domain.Insights;

namespace PizzaTracking.Application.Features.Analytics.Queries.GetLateOrders;

internal sealed class GetLateOrdersQueryHandler(IApplicationDbContext db, TimeProvider clock)
    : IQueryHandler<GetLateOrdersQuery, IReadOnlyList<LateOrderDto>>
{
    public async Task<Result<IReadOnlyList<LateOrderDto>>> Handle(GetLateOrdersQuery request, CancellationToken ct)
    {
        var active = Order.ActiveStatuses;
        var rows = await db.Orders.AsNoTracking()
            .Where(o => active.Contains(o.Status))
            .OrderBy(o => o.CreatedAt)
            .Take(200)
            .Select(o => new { o.Id, o.OrderNumber, o.Status, o.CreatedAt, o.ConfirmedAt, o.ReadyAt, o.OutForDeliveryAt })
            .ToListAsync(ct);

        var now = clock.GetUtcNow().UtcDateTime;
        IReadOnlyList<LateOrderDto> late = rows.Select(o =>
            {
                var (start, target) = o.Status switch
                {
                    OrderStatus.Confirmed or OrderStatus.Preparing => (o.ConfirmedAt ?? o.CreatedAt, 20),
                    OrderStatus.Ready => (o.ReadyAt ?? o.CreatedAt, 10),
                    OrderStatus.OutForDelivery => (o.OutForDeliveryAt ?? o.CreatedAt, 40),
                    _ => (o.CreatedAt, 5)
                };
                return new LateOrderDto(o.Id, o.OrderNumber, o.Status, (int)(now - start).TotalMinutes, target);
            })
            .Where(o => o.MinutesInStage > o.TargetMinutes)
            .OrderByDescending(o => o.MinutesInStage - o.TargetMinutes)
            .ToList();
        return Result.Success(late);
    }
}
