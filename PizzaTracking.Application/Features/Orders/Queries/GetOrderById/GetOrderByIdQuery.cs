using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Orders.Common;

namespace PizzaTracking.Application.Features.Orders.Queries.GetOrderById;

/// <summary>Order details for the tracking page (customer owner, assigned driver or admin).</summary>
public sealed record GetOrderByIdQuery(Guid OrderId) : IQuery<OrderDetailsDto>;
