using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Orders.Common;

namespace PizzaTracking.Application.Features.Orders.Queries.GetActiveOrder;

/// <summary>Most recent non-terminal order of the current customer (for the "track" banner).</summary>
public sealed record GetActiveOrderQuery : IQuery<OrderSummaryDto>;
