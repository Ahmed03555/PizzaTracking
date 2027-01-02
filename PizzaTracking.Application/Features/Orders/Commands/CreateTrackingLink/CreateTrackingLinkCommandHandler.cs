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

namespace PizzaTracking.Application.Features.Orders.Commands.CreateTrackingLink;

internal sealed class CreateTrackingLinkCommandHandler(
    IApplicationDbContext db, ICurrentUser user, ITrackingLinkService links)
    : ICommandHandler<CreateTrackingLinkCommand, TrackingLink>
{
    public async Task<Result<TrackingLink>> Handle(CreateTrackingLinkCommand request, CancellationToken ct)
    {
        var userId = user.RequiredUserId;
        var owned = await db.Orders.AnyAsync(o => o.Id == request.OrderId && o.CustomerId == userId, ct);
        if (!owned) return OrderErrors.NotFound;
        return links.Create(request.OrderId);
    }
}
