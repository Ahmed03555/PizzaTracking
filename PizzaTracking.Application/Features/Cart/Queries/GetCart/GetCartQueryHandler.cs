using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Features.Cart.Queries.GetCart;

/// <summary>
/// One SQL statement: CartItems JOIN Pizzas, only the needed columns.
/// Prices are read live from Pizza (cart does not store prices).
/// </summary>
internal sealed class GetCartQueryHandler(IApplicationDbContext db, ICurrentUser user, IAssetUrlResolver assets)
    : IQueryHandler<GetCartQuery, CartDto>
{
    public async Task<Result<CartDto>> Handle(GetCartQuery request, CancellationToken cancellationToken)
    {
        var userId = user.RequiredUserId;

        var items = await db.CartItems
            .AsNoTracking()
            .Where(i => i.Cart.UserId == userId)
            .OrderBy(i => i.Pizza.Name)
            .Select(i => new CartItemDto(
                i.Id,
                i.PizzaId,
                i.Pizza.Name,
                i.Pizza.ImageUrl,
                i.Pizza.Price,
                i.Quantity,
                i.Pizza.Price * i.Quantity,
                i.Pizza.IsAvailable))
            .ToListAsync(cancellationToken);

        if (items.Count == 0)
            return CartDto.Empty;

        var resolved = items.Select(i => i with { ImageUrl = assets.Resolve(i.ImageUrl) }).ToList();
        return new CartDto(resolved, resolved.Sum(i => i.LineTotal), resolved.Sum(i => i.Quantity));
    }
}
