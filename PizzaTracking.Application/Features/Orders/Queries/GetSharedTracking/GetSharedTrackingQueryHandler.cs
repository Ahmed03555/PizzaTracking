using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Orders.Common;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;
using PizzaTracking.Domain.Insights;

namespace PizzaTracking.Application.Features.Orders.Queries.GetSharedTracking;

internal sealed class GetSharedTrackingQueryHandler(
    IApplicationDbContext db, ICacheService cache, IDriverLocationStore locations,
    ITrackingLinkService links, TimeProvider clock) : IQueryHandler<GetSharedTrackingQuery, EtaDto>
{
    public async Task<Result<EtaDto>> Handle(GetSharedTrackingQuery request, CancellationToken ct)
    {
        if (links.Validate(request.Token) is not { } orderId ||
            await EtaReader.LoadAsync(db, orderId, ct) is not { } order)
            return OrderErrors.NotFound;
        return await EtaReader.BuildAsync(order, db, cache, locations, clock.GetUtcNow().UtcDateTime, ct);
    }
}
