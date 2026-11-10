using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Deliveries.Commands.AcceptDelivery;

/// <summary>Driver accepts the delivery assigned to them.</summary>
public sealed record AcceptDeliveryCommand(Guid OrderId) : ICommand;
