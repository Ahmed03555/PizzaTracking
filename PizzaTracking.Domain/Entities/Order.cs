using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Domain.Entities;

/// <summary>
/// Order aggregate. All status changes go through <see cref="ChangeStatus"/> so the
/// transition rules (docs §5.4) live in ONE place and are unit-testable.
/// </summary>
public class Order : BaseEntity
{
    /// <summary>Allowed transitions. Static + readonly → built once, zero allocations at runtime.</summary>
    private static readonly IReadOnlyDictionary<OrderStatus, OrderStatus[]> AllowedTransitions =
        new Dictionary<OrderStatus, OrderStatus[]>
        {
            [OrderStatus.Pending] = new[] { OrderStatus.Confirmed, OrderStatus.Cancelled },
            [OrderStatus.Confirmed] = new[] { OrderStatus.Preparing, OrderStatus.Cancelled },
            [OrderStatus.Preparing] = new[] { OrderStatus.Ready },
            [OrderStatus.Ready] = new[] { OrderStatus.OutForDelivery },
            [OrderStatus.OutForDelivery] = new[] { OrderStatus.Delivered },
            [OrderStatus.Delivered] = Array.Empty<OrderStatus>(),
            [OrderStatus.Cancelled] = Array.Empty<OrderStatus>()
        };

    /// <summary>Statuses considered "active" (not terminal).</summary>
    public static readonly OrderStatus[] ActiveStatuses =
    {
        OrderStatus.Pending, OrderStatus.Confirmed, OrderStatus.Preparing,
        OrderStatus.Ready, OrderStatus.OutForDelivery
    };

    public string OrderNumber { get; set; } = default!;
    public Guid CustomerId { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public decimal TotalAmount { get; set; }
    public string DeliveryAddress { get; set; } = default!;
    public double? DeliveryLatitude { get; set; }
    public double? DeliveryLongitude { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? PreparingAt { get; set; }
    public DateTime? ReadyAt { get; set; }
    public DateTime? OutForDeliveryAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancelledReason { get; set; }

    /// <summary>Optimistic concurrency token (two admins editing the same order → 409).</summary>
    public byte[] RowVersion { get; set; } = default!;

    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public Delivery? Delivery { get; set; }

    public bool IsActive => Status is not (OrderStatus.Delivered or OrderStatus.Cancelled);

    /// <summary>Factory: guarantees a new order always starts in a valid state.</summary>
    public static Result<Order> Create(
        Guid customerId,
        string orderNumber,
        string deliveryAddress,
        double? latitude,
        double? longitude,
        string? notes,
        IReadOnlyCollection<OrderItem> items,
        DateTime nowUtc)
    {
        if (items.Count == 0)
            return OrderErrors.EmptyOrder;

        var order = new Order
        {
            CustomerId = customerId,
            OrderNumber = orderNumber,
            DeliveryAddress = deliveryAddress.Trim(),
            DeliveryLatitude = latitude,
            DeliveryLongitude = longitude,
            Notes = notes,
            CreatedAt = nowUtc,
            Status = OrderStatus.Pending,
            // Total is ALWAYS calculated server-side from snapshot prices.
            TotalAmount = items.Sum(i => i.LineTotal),
            OrderItems = items.ToList()
        };

        return order;
    }

    public bool CanTransitionTo(OrderStatus next) =>
        AllowedTransitions.TryGetValue(Status, out var allowed) && Array.IndexOf(allowed, next) >= 0;

    /// <summary>Single entry point for every status change. Sets the matching timestamp.</summary>
    public Result ChangeStatus(OrderStatus next, DateTime nowUtc, string? reason = null)
    {
        if (!CanTransitionTo(next))
            return OrderErrors.InvalidTransition(Status, next);

        switch (next)
        {
            case OrderStatus.Confirmed: ConfirmedAt = nowUtc; break;
            case OrderStatus.Preparing: PreparingAt = nowUtc; break;
            case OrderStatus.Ready: ReadyAt = nowUtc; break;
            case OrderStatus.OutForDelivery: OutForDeliveryAt = nowUtc; break;
            case OrderStatus.Delivered: DeliveredAt = nowUtc; break;
            case OrderStatus.Cancelled:
                CancelledAt = nowUtc;
                CancelledReason = reason;
                break;
        }

        Status = next;
        return Result.Success();
    }

    /// <summary>Customer may cancel only their own order and only while Pending.</summary>
    public Result CancelByCustomer(Guid customerId, DateTime nowUtc, string? reason)
    {
        if (CustomerId != customerId)
            return OrderErrors.NotFound; // 404 instead of 403 → don't leak existence

        if (Status != OrderStatus.Pending)
            return OrderErrors.CannotCancel;

        return ChangeStatus(OrderStatus.Cancelled, nowUtc, reason ?? "Cancelled by customer");
    }
}
