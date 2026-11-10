using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Common.Models;
using PizzaTracking.Application.Features.Orders.Common;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Features.Orders.Queries.GetMyOrders;

/// <summary>Served by index IX_Orders_CustomerId_CreatedAt (filter + sort in one index seek).</summary>
internal sealed class GetMyOrdersQueryHandler(IApplicationDbContext db, ICurrentUser user)
    : IQueryHandler<GetMyOrdersQuery, PagedResult<OrderSummaryDto>>
{
    public async Task<Result<PagedResult<OrderSummaryDto>>> Handle(GetMyOrdersQuery request, CancellationToken cancellationToken)
    {
        var customerId = user.RequiredUserId;
        var query = db.Orders.AsNoTracking().Where(o => o.CustomerId == customerId);

        if (request.Status is { } status)
            query = query.Where(o => o.Status == status);

        var page = await query
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrderSummaryDto(o.Id, o.OrderNumber, o.Status, o.TotalAmount, o.CreatedAt, o.OrderItems.Count))
            .ToPagedResultAsync(new PageRequest(request.PageNumber, request.PageSize), cancellationToken);

        return page;
    }
}
