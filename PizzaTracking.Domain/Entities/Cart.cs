namespace PizzaTracking.Domain.Entities;

/// <summary>One server-side cart per customer (survives devices).</summary>
public class Cart : BaseEntity
{
    public const int MaxQuantityPerLine = 20;

    public Guid UserId { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

    /// <summary>Same pizza merges into one line (unique CartId+PizzaId index backs this up).</summary>
    public CartItem AddOrIncrease(Guid pizzaId, int quantity, DateTime nowUtc)
    {
        var existing = CartItems.FirstOrDefault(i => i.PizzaId == pizzaId);
        if (existing is not null)
        {
            existing.Quantity = Math.Min(existing.Quantity + quantity, MaxQuantityPerLine);
            UpdatedAt = nowUtc;
            return existing;
        }

        var item = new CartItem { CartId = Id, PizzaId = pizzaId, Quantity = quantity };
        CartItems.Add(item);
        UpdatedAt = nowUtc;
        return item;
    }
}
