using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Common.Models;
using PizzaTracking.Application.Features.Orders.Common;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Features.Orders.Queries.GetAdminOrders;

/// <summary>
/// N+1 FIX: customer names live in the Identity tables. Instead of one lookup per row
/// (20 rows = 20 queries), we collect the distinct ids of the page and resolve them
/// in ONE batched query → 3 queries total (count + page + names) whatever the page size.
/// </summary>
internal sealed class GetAdminOrdersQueryHandler(IApplicationDbContext db, IIdentityService identity)
    : IQueryHandler<GetAdminOrdersQuery, PagedResult<AdminOrderSummaryDto>>
{
    public async Task<Result<PagedResult<AdminOrderSummaryDto>>> Handle(GetAdminOrdersQuery request, CancellationToken cancellationToken)
    {
        var query = db.Orders.AsNoTracking();

        if (request.Statuses is { Count: > 0 } statuses)
            query = query.Where(o => statuses.Contains(o.Status)); // uses IX_Orders_Status_CreatedAt

        if (request.FromDate is { } from)
            query = query.Where(o => o.CreatedAt >= from.ToUniversalTime());

        if (request.ToDate is { } to)
        {
            var endExclusive = to.ToUniversalTime().Date.AddDays(1); // "toDate" includes the whole day
            query = query.Where(o => o.CreatedAt < endExclusive);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToUpperInvariant();
            query = query.Where(o => o.OrderNumber.StartsWith(term)); // index seek on unique OrderNumber
        }

        var page = await query
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new AdminOrderSummaryDto(
                o.Id, o.OrderNumber, o.Status, o.TotalAmount, o.CreatedAt,
                o.OrderItems.Count, o.CustomerId, null, o.DeliveryAddress))
            .ToPagedResultAsync(new PageRequest(request.PageNumber, request.PageSize), cancellationToken);

        if (page.Items.Count == 0)
            return page;

        var customerIds = page.Items.Select(o => o.CustomerId).Distinct().ToArray();
        var names = await identity.GetDisplayNamesAsync(customerIds, cancellationToken);

        var items = page.Items
            .Select(o => o with { CustomerName = names.GetValueOrDefault(o.CustomerId) })
            .ToList();

        return page with { Items = items };
    }
}
