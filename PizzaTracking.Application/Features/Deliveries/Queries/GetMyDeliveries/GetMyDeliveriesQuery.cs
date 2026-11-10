using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Enums;

namespace PizzaTracking.Application.Features.Deliveries.Queries.GetMyDeliveries;

/// <summary>Deliveries assigned to the current driver (active ones first, then the last 20 finished).</summary>
public sealed record GetMyDeliveriesQuery : IQuery<IReadOnlyList<DriverDeliveryDto>>;

public sealed record DriverDeliveryDto(
    Guid DeliveryId,
    Guid OrderId,
    string OrderNumber,
    OrderStatus OrderStatus,
    DeliveryStatus DeliveryStatus,
    string DeliveryAddress,
    double? DeliveryLatitude,
    double? DeliveryLongitude,
    string? Notes,
    decimal TotalAmount,
    DateTime AssignedAt,
    Guid CustomerId,
    string? CustomerName,
    IReadOnlyList<DriverDeliveryItemDto> Items);

public sealed record DriverDeliveryItemDto(string PizzaName, int Quantity);
