using PizzaTracking.Domain.Common;

namespace PizzaTracking.Domain.Errors;

public static class CartErrors
{
    public static readonly Error ItemNotFound = Error.NotFound("Cart.ItemNotFound", "Cart item not found.");
    public static readonly Error InvalidQuantity = Error.Validation("Cart.InvalidQuantity", "Quantity must be between 1 and 20.");
}
