namespace PizzaTracking.Domain.Enums;

/// <summary>Delivery state machine: Assigned → Accepted → InTransit → Completed (or Cancelled).</summary>
public enum DeliveryStatus
{
    Assigned = 0,
    Accepted = 1,
    InTransit = 2,
    Completed = 3,
    Cancelled = 4
}
