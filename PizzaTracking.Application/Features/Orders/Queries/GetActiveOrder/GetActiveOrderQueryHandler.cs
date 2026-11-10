using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Orders.Common;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Orders.Queries.GetActiveOrder;

internal sealed class GetActiveOrderQueryHandler(IApplicationDbContext db, ICurrentUser user)
    : IQueryHandler<GetActiveOrderQuery, OrderSummaryDto>
{
    public async Task<Result<OrderSummaryDto>> Handle(GetActiveOrderQuery request, CancellationToken cancellationToken)
    {
        var customerId = user.RequiredUserId;

        var order = await db.Orders
            .AsNoTracking()
            .Where(o => o.CustomerId == customerId &&
                        o.Status != OrderStatus.Delivered &&
                        o.Status != OrderStatus.Cancelled)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrderSummaryDto(o.Id, o.OrderNumber, o.Status, o.TotalAmount, o.CreatedAt, o.OrderItems.Count))
            .FirstOrDefaultAsync(cancellationToken);

        return order is null ? OrderErrors.NoActiveOrder : order;
    }
}
