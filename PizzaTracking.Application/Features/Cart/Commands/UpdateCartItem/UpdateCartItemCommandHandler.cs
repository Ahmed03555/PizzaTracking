using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Cart.Commands.UpdateCartItem;

/// <summary>
/// Single UPDATE statement (ExecuteUpdateAsync) - no SELECT, no change tracking.
/// The WHERE includes the owner, so a customer can never touch someone else's cart.
/// </summary>
internal sealed class UpdateCartItemCommandHandler(IApplicationDbContext db, ICurrentUser user)
    : ICommandHandler<UpdateCartItemCommand>
{
    public async Task<Result> Handle(UpdateCartItemCommand request, CancellationToken cancellationToken)
    {
        var userId = user.RequiredUserId;

        var affected = await db.CartItems
            .Where(i => i.Id == request.ItemId && i.Cart.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.Quantity, request.Quantity), cancellationToken);

        return affected == 0 ? CartErrors.ItemNotFound : Result.Success();
    }
}
