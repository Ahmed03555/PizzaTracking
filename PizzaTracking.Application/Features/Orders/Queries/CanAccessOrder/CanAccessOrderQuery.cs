using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Orders.Queries.CanAccessOrder;

/// <summary>Used by the SignalR hub before joining group "order-{id}" (never trust the client id).</summary>
public sealed record CanAccessOrderQuery(Guid OrderId) : IQuery<bool>;
