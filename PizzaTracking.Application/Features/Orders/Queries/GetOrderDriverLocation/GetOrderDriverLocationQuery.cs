using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Orders.Common;

namespace PizzaTracking.Application.Features.Orders.Queries.GetOrderDriverLocation;

/// <summary>Initial map position on page load / SignalR reconnect (live updates come via SignalR).</summary>
public sealed record GetOrderDriverLocationQuery(Guid OrderId) : IQuery<DriverLocationDto>;
