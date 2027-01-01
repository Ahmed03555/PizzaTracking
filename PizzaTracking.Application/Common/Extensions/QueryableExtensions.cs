using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Models;

namespace PizzaTracking.Application.Common.Extensions;

public static class QueryableExtensions
{
    /// <summary>
    /// Applies Skip/Take and counts in the database (never in memory).
    /// The query MUST already be ordered and projected (Select) to a DTO,
    /// so SQL only returns the columns we really need.
    /// </summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        PageRequest page,
        CancellationToken ct = default)
    {
        var items = await query
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(ct);

        // A partially filled page already tells us the total, so the second (COUNT) query is skipped.
        var total = items.Count < page.PageSize && (items.Count > 0 || page.Skip == 0)
            ? page.Skip + items.Count
            : await query.CountAsync(ct);

        return new PagedResult<T>(items, page.PageNumber, page.PageSize, total);
    }
}
