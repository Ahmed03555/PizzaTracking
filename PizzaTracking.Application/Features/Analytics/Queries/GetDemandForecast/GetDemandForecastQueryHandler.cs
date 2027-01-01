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

namespace PizzaTracking.Application.Features.Analytics.Queries.GetDemandForecast;

internal sealed class GetDemandForecastQueryHandler(IApplicationDbContext db, RestaurantClock restaurant, TimeProvider clock)
    : IQueryHandler<GetDemandForecastQuery, DemandForecastDto>
{
    public async Task<Result<DemandForecastDto>> Handle(GetDemandForecastQuery request, CancellationToken ct)
    {
        var tomorrow = DateOnly.FromDateTime(restaurant.ToLocal(clock.GetUtcNow().UtcDateTime)).AddDays(1);
        var since = restaurant.StartOfDayUtc(tomorrow.AddDays(-56));
        var times = await db.Orders.AsNoTracking()
            .Where(o => o.CreatedAt >= since && o.Status != OrderStatus.Cancelled)
            .Select(o => o.CreatedAt)
            .ToListAsync(ct);
        var local = times.Select(restaurant.ToLocal).ToList();
        return new DemandForecastDto(tomorrow, DemandForecaster.ByHour(local, tomorrow));
    }
}
