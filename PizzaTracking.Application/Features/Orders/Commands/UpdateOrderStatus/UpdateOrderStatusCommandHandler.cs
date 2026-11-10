using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Orders.Commands.UpdateOrderStatus;

/// <summary>Load → domain validates transition → save (RowVersion) → notify after commit.</summary>
internal sealed class UpdateOrderStatusCommandHandler(
    IApplicationDbContext db,
    IRealtimeNotifier notifier,
    TimeProvider clock) : ICommandHandler<UpdateOrderStatusCommand>
{
    public async Task<Result> Handle(UpdateOrderStatusCommand request, CancellationToken cancellationToken)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);
        if (order is null)
            return OrderErrors.NotFound;

        var now = clock.GetUtcNow().UtcDateTime;
        var changed = order.ChangeStatus(request.Status, now, request.Reason);
        if (changed.IsFailure)
            return changed;

        var saved = await db.SaveChangesWithConcurrencyAsync(OrderErrors.ConcurrencyConflict, cancellationToken);
        if (saved.IsFailure)
            return saved;

        await notifier.OrderStatusChangedAsync(order.Id, order.Status, now, request.Reason, cancellationToken);
        return Result.Success();
    }
}
