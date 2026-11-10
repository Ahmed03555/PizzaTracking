using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Enums;

namespace PizzaTracking.Application.Features.Orders.Queries.GetDashboardStats;

/// <summary>Counters for the admin dashboard header.</summary>
public sealed record GetDashboardStatsQuery : IQuery<DashboardStatsDto>;

public sealed record DashboardStatsDto(
    IReadOnlyDictionary<OrderStatus, int> TodayByStatus,
    decimal TodayRevenue,
    int AvailableDrivers);
