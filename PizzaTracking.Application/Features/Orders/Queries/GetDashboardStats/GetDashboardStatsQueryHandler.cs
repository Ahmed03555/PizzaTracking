using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Enums;

using PizzaTracking.Domain.Insights;

namespace PizzaTracking.Application.Features.Orders.Queries.GetDashboardStats;

/// <summary>
/// ONE GROUP BY query for all status counters + revenue (instead of 7 COUNT queries),
/// plus one COUNT for drivers.
/// </summary>
internal sealed class GetDashboardStatsQueryHandler(IApplicationDbContext db, TimeProvider clock, RestaurantClock restaurant)
    : IQueryHandler<GetDashboardStatsQuery, DashboardStatsDto>
{
    public async Task<Result<DashboardStatsDto>> Handle(GetDashboardStatsQuery request, CancellationToken cancellationToken)
    {
        var todayUtc = restaurant.StartOfDayUtc(DateOnly.FromDateTime(restaurant.ToLocal(clock.GetUtcNow().UtcDateTime)));

        var groups = await db.Orders
            .AsNoTracking()
            .Where(o => o.CreatedAt >= todayUtc)
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count(), Revenue = g.Sum(o => o.TotalAmount) })
            .ToListAsync(cancellationToken);

        var availableDrivers = await db.Drivers.CountAsync(d => d.IsActive && d.IsAvailable, cancellationToken);

        var byStatus = Enum.GetValues<OrderStatus>()
            .ToDictionary(s => s, s => groups.FirstOrDefault(g => g.Status == s)?.Count ?? 0);

        var revenue = groups.Where(g => g.Status != OrderStatus.Cancelled).Sum(g => g.Revenue);

        return new DashboardStatsDto(byStatus, revenue, availableDrivers);
    }
}
