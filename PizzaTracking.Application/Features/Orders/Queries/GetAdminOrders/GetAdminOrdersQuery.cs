using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Common.Models;
using PizzaTracking.Application.Features.Orders.Common;
using PizzaTracking.Domain.Enums;

namespace PizzaTracking.Application.Features.Orders.Queries.GetAdminOrders;

/// <summary>Admin board: all orders, filterable by status list, date range and order number.</summary>
public sealed record GetAdminOrdersQuery(
    IReadOnlyList<OrderStatus>? Statuses,
    DateTime? FromDate,
    DateTime? ToDate,
    string? Search,
    int? PageNumber = 1,
    int? PageSize = PageRequest.DefaultPageSize) : IQuery<PagedResult<AdminOrderSummaryDto>>;
