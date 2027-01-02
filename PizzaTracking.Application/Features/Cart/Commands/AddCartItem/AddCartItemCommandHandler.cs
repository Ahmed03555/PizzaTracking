using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Errors;
using CartEntity = PizzaTracking.Domain.Entities.Cart;

namespace PizzaTracking.Application.Features.Cart.Commands.AddCartItem;

internal sealed class AddCartItemCommandHandler(IApplicationDbContext db, ICurrentUser user, TimeProvider clock)
    : ICommandHandler<AddCartItemCommand, Guid>
{
    public async Task<Result<Guid>> Handle(AddCartItemCommand request, CancellationToken cancellationToken)
    {
        var userId = user.RequiredUserId;

        var pizzaAvailable = await db.Pizzas
            .AnyAsync(p => p.Id == request.PizzaId && p.IsAvailable && p.Category.IsActive, cancellationToken);
        if (!pizzaAvailable)
            return PizzaErrors.NotAvailable;

        var now = clock.GetUtcNow().UtcDateTime;
        var cart = await db.Carts
            .Include(c => c.CartItems)
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

        if (cart is null)
        {
            cart = new CartEntity { UserId = userId, UpdatedAt = now };
            db.Carts.Add(cart);
        }

        var isNewLine = cart.CartItems.All(i => i.PizzaId != request.PizzaId);
        var item = cart.AddOrIncrease(request.PizzaId, request.Quantity, now);

        // Ids are generated client-side (Guid), so EF would treat a new line found through the
        // navigation as an EXISTING row. Mark it Added explicitly → INSERT, not UPDATE.
        if (isNewLine)
            db.CartItems.Add(item);

        await db.SaveChangesAsync(cancellationToken);

        return item.Id;
    }
}
