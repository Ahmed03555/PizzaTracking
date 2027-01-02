using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Pizzas.Queries.GetPizzas;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;
using PizzaTracking.Domain.Insights;

namespace PizzaTracking.Application.Features.Analytics.Queries.GetAnalytics;

internal sealed class GetAnalyticsQueryHandler(
    IApplicationDbContext db, ICacheService cache, RestaurantClock restaurant, TimeProvider clock)
    : IQueryHandler<GetAnalyticsQuery, AnalyticsDto>
{
    public async Task<Result<AnalyticsDto>> Handle(GetAnalyticsQuery request, CancellationToken ct) =>
        await cache.GetOrCreateAsync($"analytics:{request.Days}", t => LoadAsync(request.Days, t),
            TimeSpan.FromMinutes(5), cancellationToken: ct);

    private async Task<AnalyticsDto> LoadAsync(int days, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(restaurant.ToLocal(clock.GetUtcNow().UtcDateTime));
        var since = restaurant.StartOfDayUtc(today.AddDays(1 - days));

        var orders = await db.Orders.AsNoTracking()
            .Where(o => o.CreatedAt >= since)
            .Select(o => new { o.CreatedAt, o.Status, o.TotalAmount, o.CustomerId, o.DeliveredAt })
            .ToListAsync(ct);

        var top = await db.OrderItems.AsNoTracking()
            .Where(i => i.Order.CreatedAt >= since && i.Order.Status != OrderStatus.Cancelled)
            .GroupBy(i => new { i.PizzaId, i.PizzaNameSnapshot })
            .Select(g => new { g.Key.PizzaId, g.Key.PizzaNameSnapshot, Quantity = g.Sum(x => x.Quantity), Revenue = g.Sum(x => x.LineTotal) })
            .OrderByDescending(x => x.Quantity)
            .Take(5)
            .ToListAsync(ct);

        var sold = orders.Where(o => o.Status != OrderStatus.Cancelled)
            .Select(o => new { Local = restaurant.ToLocal(o.CreatedAt), o.TotalAmount, o.CustomerId })
            .ToList();
        var revenue = sold.Sum(o => o.TotalAmount);
        var customers = sold.GroupBy(o => o.CustomerId).ToList();
        var durations = orders.Where(o => o.DeliveredAt.HasValue)
            .Select(o => (o.DeliveredAt!.Value - o.CreatedAt).TotalMinutes).ToList();
        var hours = new int[24];
        foreach (var o in sold) hours[o.Local.Hour]++;

        return new AnalyticsDto(
            orders.Count,
            revenue,
            sold.Count == 0 ? 0 : Math.Round(revenue / sold.Count, 2),
            orders.Count == 0 ? 0 : Math.Round((orders.Count - sold.Count) / (double)orders.Count, 3),
            customers.Count == 0 ? 0 : Math.Round(customers.Count(g => g.Count() > 1) / (double)customers.Count, 3),
            durations.Count == 0 ? null : Math.Round(durations.Average(), 1),
            sold.GroupBy(o => DateOnly.FromDateTime(o.Local)).OrderBy(g => g.Key)
                .Select(g => new DailySalesDto(g.Key, g.Count(), g.Sum(o => o.TotalAmount))).ToList(),
            hours,
            top.Select(x => new TopPizzaDto(x.PizzaId, x.PizzaNameSnapshot, x.Quantity, x.Revenue)).ToList());
    }
}
