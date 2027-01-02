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

namespace PizzaTracking.Application.Features.Orders.Queries.GetOrderEta;

internal sealed class GetOrderEtaQueryHandler(
    IApplicationDbContext db, ICacheService cache, IDriverLocationStore locations, ICurrentUser user, TimeProvider clock)
    : IQueryHandler<GetOrderEtaQuery, EtaDto>
{
    public async Task<Result<EtaDto>> Handle(GetOrderEtaQuery request, CancellationToken ct)
    {
        var order = await EtaReader.LoadAsync(db, request.OrderId, ct);
        if (order is null || !OrderAccess.CanView(user, order.CustomerId, order.DriverId))
            return OrderErrors.NotFound;
        return await EtaReader.BuildAsync(order, db, cache, locations, clock.GetUtcNow().UtcDateTime, ct);
    }
}
