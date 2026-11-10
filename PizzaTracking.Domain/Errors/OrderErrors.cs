using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Enums;

namespace PizzaTracking.Domain.Errors;

/// <summary>All order-related failures in one place (no magic strings in handlers).</summary>
public static class OrderErrors
{
    public static readonly Error NotFound = Error.NotFound("Order.NotFound", "Order not found.");
    public static readonly Error EmptyOrder = Error.Validation("Order.Empty", "An order must contain at least one item.");
    public static readonly Error EmptyCart = Error.Conflict("Order.CartEmpty", "Your cart is empty.");
    public static readonly Error CannotCancel = Error.Conflict("Order.CannotCancel", "Only pending orders can be cancelled.");
    public static readonly Error NotReadyForDriver = Error.Conflict("Order.NotReady", "A driver can only be assigned to a Ready order.");
    public static readonly Error AlreadyAssigned = Error.Conflict("Order.AlreadyAssigned", "This order already has a driver.");
    public static readonly Error ConcurrencyConflict = Error.Conflict("Order.Concurrency", "The order was modified by someone else. Refresh and try again.");
    public static readonly Error NoActiveOrder = Error.NotFound("Order.NoActive", "You have no active order.");

    public static Error InvalidTransition(OrderStatus from, OrderStatus to) =>
        Error.Conflict("Order.InvalidTransition", $"Cannot change order status from {from} to {to}.");
}
