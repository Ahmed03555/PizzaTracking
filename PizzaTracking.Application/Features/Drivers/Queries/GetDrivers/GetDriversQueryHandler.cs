using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Enums;

namespace PizzaTracking.Application.Features.Drivers.Queries.GetDrivers;

/// <summary>
/// "HasActiveDelivery" is an EXISTS sub-query inside the same SQL (not one query per driver),
/// and names are resolved in one batch → 2 queries total, no N+1.
/// </summary>
internal sealed class GetDriversQueryHandler(IApplicationDbContext db, IIdentityService identity)
    : IQueryHandler<GetDriversQuery, IReadOnlyList<DriverDto>>
{
    public async Task<Result<IReadOnlyList<DriverDto>>> Handle(GetDriversQuery request, CancellationToken cancellationToken)
    {
        var query = db.Drivers.AsNoTracking().Where(d => d.IsActive);
        if (request.OnlyAvailable)
            query = query.Where(d => d.IsAvailable);

        var drivers = await query
            .Select(d => new DriverDto(
                d.Id,
                d.UserId,
                null,
                d.VehicleInfo,
                d.IsAvailable,
                d.IsActive,
                d.Deliveries.Any(x => x.Status == DeliveryStatus.Assigned ||
                                      x.Status == DeliveryStatus.Accepted ||
                                      x.Status == DeliveryStatus.InTransit)))
            .ToListAsync(cancellationToken);

        if (drivers.Count == 0)
            return Result.Success<IReadOnlyList<DriverDto>>(drivers);

        var names = await identity.GetDisplayNamesAsync(drivers.Select(d => d.UserId).ToArray(), cancellationToken);

        IReadOnlyList<DriverDto> result = drivers
            .Select(d => d with { Name = names.GetValueOrDefault(d.UserId) })
            .OrderBy(d => d.Name)
            .ToList();

        return Result.Success(result);
    }
}
