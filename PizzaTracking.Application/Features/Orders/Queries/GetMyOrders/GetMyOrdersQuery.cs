using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Common.Models;
using PizzaTracking.Application.Features.Orders.Common;
using PizzaTracking.Domain.Enums;

namespace PizzaTracking.Application.Features.Orders.Queries.GetMyOrders;

/// <summary>Customer order history (paged, newest first).</summary>
public sealed record GetMyOrdersQuery(
    OrderStatus? Status,
    int? PageNumber = 1,
    int? PageSize = PageRequest.DefaultPageSize) : IQuery<PagedResult<OrderSummaryDto>>;
