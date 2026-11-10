namespace PizzaTracking.Domain.Entities;

/// <summary>
/// A line in an order. Name and price are SNAPSHOTS so later menu changes
/// never alter historical orders.
/// </summary>
public class OrderItem : BaseEntity
{
    public Guid OrderId { get; set; }
    public Guid PizzaId { get; set; }
    public string PizzaNameSnapshot { get; set; } = default!;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }

    public Order Order { get; set; } = default!;
    public Pizza Pizza { get; set; } = default!;

    public static OrderItem Snapshot(Guid pizzaId, string pizzaName, decimal unitPrice, int quantity) => new()
    {
        PizzaId = pizzaId,
        PizzaNameSnapshot = pizzaName,
        UnitPrice = unitPrice,
        Quantity = quantity,
        LineTotal = unitPrice * quantity
    };
}
