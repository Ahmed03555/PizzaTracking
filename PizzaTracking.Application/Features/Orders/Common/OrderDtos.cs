using PizzaTracking.Domain.Enums;

namespace PizzaTracking.Application.Features.Orders.Common;

/// <summary>Light row for lists (history, admin board). ItemCount comes from a SQL sub-query.</summary>
public sealed record OrderSummaryDto(
    Guid Id,
    string OrderNumber,
    OrderStatus Status,
    decimal TotalAmount,
    DateTime CreatedAt,
    int ItemCount);

public sealed record AdminOrderSummaryDto(
    Guid Id,
    string OrderNumber,
    OrderStatus Status,
    decimal TotalAmount,
    DateTime CreatedAt,
    int ItemCount,
    Guid CustomerId,
    string? CustomerName,
    string DeliveryAddress);

public sealed record OrderItemDto(Guid PizzaId, string PizzaName, decimal UnitPrice, int Quantity, decimal LineTotal);

public sealed record OrderTimelineDto(
    DateTime CreatedAt,
    DateTime? ConfirmedAt,
    DateTime? PreparingAt,
    DateTime? ReadyAt,
    DateTime? OutForDeliveryAt,
    DateTime? DeliveredAt,
    DateTime? CancelledAt);

public sealed record OrderDriverDto(Guid DriverId, string? Name, DeliveryStatus DeliveryStatus);

public sealed record DriverLocationDto(double Latitude, double Longitude, DateTime RecordedAt);

/// <summary>Everything the tracking page needs in ONE response (fewer round-trips for the client).</summary>
public sealed record OrderDetailsDto(
    Guid Id,
    string OrderNumber,
    OrderStatus Status,
    decimal TotalAmount,
    string DeliveryAddress,
    double? DeliveryLatitude,
    double? DeliveryLongitude,
    string? Notes,
    string? CancelledReason,
    OrderTimelineDto Timeline,
    IReadOnlyList<OrderItemDto> Items,
    OrderDriverDto? Driver,
    DriverLocationDto? DriverLocation);
