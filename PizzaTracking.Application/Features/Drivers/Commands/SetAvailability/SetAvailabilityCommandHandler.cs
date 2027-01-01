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

namespace PizzaTracking.Application.Features.Drivers.Commands.SetAvailability;

internal sealed class SetAvailabilityCommandHandler(IApplicationDbContext db, ICurrentUser user)
    : ICommandHandler<SetAvailabilityCommand>
{
    public async Task<Result> Handle(SetAvailabilityCommand request, CancellationToken ct)
    {
        if (user.DriverId is not { } driverId) return DriverErrors.ProfileMissing;
        var active = Delivery.ActiveStatuses;
        var affected = await db.Drivers
            .Where(d => d.Id == driverId && d.IsActive && !d.Deliveries.Any(x => active.Contains(x.Status)))
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.IsAvailable, request.IsAvailable), ct);
        return affected == 0 ? DriverErrors.NotAvailable : Result.Success();
    }
}
