namespace PizzaTracking.Application.Features.Cart.Queries.GetCart;

public sealed record CartDto(IReadOnlyList<CartItemDto> Items, decimal Total, int ItemCount)
{
    public static readonly CartDto Empty = new(Array.Empty<CartItemDto>(), 0m, 0);
}

public sealed record CartItemDto(
    Guid Id,
    Guid PizzaId,
    string PizzaName,
    string? ImageUrl,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal,
    bool IsAvailable);
