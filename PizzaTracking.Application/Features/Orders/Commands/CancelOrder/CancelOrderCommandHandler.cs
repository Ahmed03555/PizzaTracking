using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Orders.Commands.CancelOrder;

internal sealed class CancelOrderCommandHandler(
    IApplicationDbContext db,
    ICurrentUser user,
    IRealtimeNotifier notifier,
    TimeProvider clock) : ICommandHandler<CancelOrderCommand>
{
    public async Task<Result> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);
        if (order is null)
            return OrderErrors.NotFound;

        var now = clock.GetUtcNow().UtcDateTime;
        var cancelled = order.CancelByCustomer(user.RequiredUserId, now, request.Reason);
        if (cancelled.IsFailure)
            return cancelled;

        // RowVersion protects against "customer cancels while admin confirms" (docs §32).
        var saved = await db.SaveChangesWithConcurrencyAsync(OrderErrors.ConcurrencyConflict, cancellationToken);
        if (saved.IsFailure)
            return saved;

        await notifier.OrderStatusChangedAsync(order.Id, OrderStatus.Cancelled, now, order.CancelledReason, cancellationToken);
        return Result.Success();
    }
}
