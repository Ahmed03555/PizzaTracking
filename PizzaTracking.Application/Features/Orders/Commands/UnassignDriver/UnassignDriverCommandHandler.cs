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

namespace PizzaTracking.Application.Features.Orders.Commands.UnassignDriver;

/// <summary>Without this an order is stuck forever when a driver cannot take it.</summary>
internal sealed class UnassignDriverCommandHandler(IApplicationDbContext db, ICacheService cache)
    : ICommandHandler<UnassignDriverCommand>
{
    public async Task<Result> Handle(UnassignDriverCommand request, CancellationToken ct)
    {
        var delivery = await db.Deliveries.Include(d => d.Driver)
            .FirstOrDefaultAsync(d => d.OrderId == request.OrderId, ct);
        if (delivery is null) return DeliveryErrors.NotFound;
        if (delivery.Status is not (DeliveryStatus.Assigned or DeliveryStatus.Accepted))
            return DeliveryErrors.AlreadyStarted;

        db.Deliveries.Remove(delivery); // RowVersion: fails if the driver starts at the same moment
        delivery.Driver.IsAvailable = true;
        var saved = await db.SaveChangesWithConcurrencyAsync(OrderErrors.ConcurrencyConflict, ct);
        if (saved.IsFailure) return saved;

        await cache.RemoveAsync(CacheKeys.ActiveDelivery(delivery.DriverId), ct);
        return Result.Success();
    }
}
