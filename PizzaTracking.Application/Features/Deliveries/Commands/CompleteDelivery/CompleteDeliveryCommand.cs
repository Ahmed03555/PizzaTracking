using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Deliveries.Commands.CompleteDelivery;

/// <summary>Driver handed over the order: Delivered + driver becomes available again.</summary>
public sealed record CompleteDeliveryCommand(Guid OrderId) : ICommand;
