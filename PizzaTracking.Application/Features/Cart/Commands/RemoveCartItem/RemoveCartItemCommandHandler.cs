using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Cart.Commands.RemoveCartItem;

/// <summary>Single DELETE statement filtered by owner.</summary>
internal sealed class RemoveCartItemCommandHandler(IApplicationDbContext db, ICurrentUser user)
    : ICommandHandler<RemoveCartItemCommand>
{
    public async Task<Result> Handle(RemoveCartItemCommand request, CancellationToken cancellationToken)
    {
        var userId = user.RequiredUserId;

        var affected = await db.CartItems
            .Where(i => i.Id == request.ItemId && i.Cart.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);

        return affected == 0 ? CartErrors.ItemNotFound : Result.Success();
    }
}
