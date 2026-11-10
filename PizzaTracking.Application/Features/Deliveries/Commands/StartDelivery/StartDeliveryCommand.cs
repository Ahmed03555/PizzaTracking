using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Deliveries.Commands.StartDelivery;

/// <summary>Driver picked up the pizzas: Delivery → InTransit, Order → OutForDelivery.</summary>
public sealed record StartDeliveryCommand(Guid OrderId) : ICommand;
