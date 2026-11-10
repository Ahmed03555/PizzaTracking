using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Deliveries.Common;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Deliveries.Commands.AcceptDelivery;

internal sealed class AcceptDeliveryCommandHandler(
    IApplicationDbContext db,
    ICurrentUser user,
    ICacheService cache,
    TimeProvider clock) : ICommandHandler<AcceptDeliveryCommand>
{
    public async Task<Result> Handle(AcceptDeliveryCommand request, CancellationToken cancellationToken)
    {
        if (user.DriverId is not { } driverId)
            return DriverErrors.ProfileMissing;

        // Filter by driver id from the JWT → a driver can only touch their own delivery.
        var delivery = await db.Deliveries
            .FirstOrDefaultAsync(d => d.OrderId == request.OrderId && d.DriverId == driverId, cancellationToken);
        if (delivery is null)
            return DeliveryErrors.NotFound;

        var accepted = delivery.Accept(clock.GetUtcNow().UtcDateTime);
        if (accepted.IsFailure)
            return accepted;

        var saved = await db.SaveChangesWithConcurrencyAsync(OrderErrors.ConcurrencyConflict, cancellationToken);
        if (saved.IsFailure)
            return saved;

        await ActiveDeliveryLookup.InvalidateAsync(cache, driverId, cancellationToken);
        return Result.Success();
    }
}
