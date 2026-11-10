using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Features.Cart.Commands.ClearCart;

/// <summary>Bulk DELETE in one round-trip instead of loading + removing each row.</summary>
internal sealed class ClearCartCommandHandler(IApplicationDbContext db, ICurrentUser user) : ICommandHandler<ClearCartCommand>
{
    public async Task<Result> Handle(ClearCartCommand request, CancellationToken cancellationToken)
    {
        var userId = user.RequiredUserId;
        await db.CartItems.Where(i => i.Cart.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        return Result.Success();
    }
}
