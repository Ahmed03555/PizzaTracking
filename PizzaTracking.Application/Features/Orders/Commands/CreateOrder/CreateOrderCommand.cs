using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Orders.Commands.CreateOrder;

/// <summary>
/// Creates an order from the current cart. Client sends ONLY delivery info -
/// prices and totals are always calculated on the server.
/// </summary>
public sealed record CreateOrderCommand(
    string DeliveryAddress,
    double? Latitude,
    double? Longitude,
    string? Notes) : ICommand<CreateOrderResponse>;

public sealed record CreateOrderResponse(Guid OrderId, string OrderNumber, decimal TotalAmount);
