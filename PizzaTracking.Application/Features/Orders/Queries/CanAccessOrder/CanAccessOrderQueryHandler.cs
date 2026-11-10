using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Orders.Common;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Features.Orders.Queries.CanAccessOrder;

internal sealed class CanAccessOrderQueryHandler(IApplicationDbContext db, ICurrentUser user)
    : IQueryHandler<CanAccessOrderQuery, bool>
{
    public async Task<Result<bool>> Handle(CanAccessOrderQuery request, CancellationToken cancellationToken)
    {
        // Only 2 columns are read - the cheapest possible authorization query.
        var order = await db.Orders
            .AsNoTracking()
            .Where(o => o.Id == request.OrderId)
            .Select(o => new { o.CustomerId, DriverId = o.Delivery != null ? o.Delivery.DriverId : (Guid?)null })
            .FirstOrDefaultAsync(cancellationToken);

        return order is not null && OrderAccess.CanView(user, order.CustomerId, order.DriverId);
    }
}
