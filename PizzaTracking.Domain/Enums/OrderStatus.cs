namespace PizzaTracking.Domain.Enums;

/// <summary>Order lifecycle (see docs §5). Stored as string for readability.</summary>
public enum OrderStatus
{
    Pending = 0,
    Confirmed = 1,
    Preparing = 2,
    Ready = 3,
    OutForDelivery = 4,
    Delivered = 5,
    Cancelled = 6
}
