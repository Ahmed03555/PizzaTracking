using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;
using PizzaTracking.Domain.Insights;
using CartEntity = PizzaTracking.Domain.Entities.Cart;

namespace PizzaTracking.Application.Features.Orders.Commands.Reorder;

internal sealed class ReorderCommandHandler(IApplicationDbContext db, ICurrentUser user, TimeProvider clock)
    : ICommandHandler<ReorderCommand, ReorderResponse>
{
    public async Task<Result<ReorderResponse>> Handle(ReorderCommand request, CancellationToken ct)
    {
        var userId = user.RequiredUserId;
        var previous = await db.Orders.AsNoTracking()
            .Where(o => o.Id == request.OrderId && o.CustomerId == userId) // owner filter: no IDOR
            .Select(o => new { Items = o.OrderItems.Select(i => new { i.PizzaId, i.PizzaNameSnapshot, i.Quantity }).ToList() })
            .FirstOrDefaultAsync(ct);
        if (previous is null) return OrderErrors.NotFound;

        var ids = previous.Items.Select(i => i.PizzaId).ToList();
        var available = await db.Pizzas.AsNoTracking()
            .Where(p => ids.Contains(p.Id) && p.IsAvailable && p.Category.IsActive)
            .Select(p => p.Id)
            .ToListAsync(ct);
        if (available.Count == 0) return PizzaErrors.NotAvailable;

        var now = clock.GetUtcNow().UtcDateTime;
        var cart = await db.Carts.Include(c => c.CartItems).FirstOrDefaultAsync(c => c.UserId == userId, ct);
        if (cart is null)
        {
            cart = new CartEntity { UserId = userId, UpdatedAt = now };
            db.Carts.Add(cart);
        }

        var added = 0;
        foreach (var line in previous.Items.Where(i => available.Contains(i.PizzaId)))
        {
            var isNew = cart.CartItems.All(i => i.PizzaId != line.PizzaId);
            var item = cart.AddOrIncrease(line.PizzaId, Math.Min(line.Quantity, CartEntity.MaxQuantityPerLine), now);
            if (isNew) db.CartItems.Add(item);
            added++;
        }
        await db.SaveChangesAsync(ct);

        var missing = previous.Items.Where(i => !available.Contains(i.PizzaId)).Select(i => i.PizzaNameSnapshot).ToList();
        return new ReorderResponse(added, missing);
    }
}
