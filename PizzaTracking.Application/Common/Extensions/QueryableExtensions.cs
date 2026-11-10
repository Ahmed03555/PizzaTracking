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
        var total = await query.CountAsync(ct);
        if (total == 0 || page.Skip >= total)
            return new PagedResult<T>(Array.Empty<T>(), page.PageNumber, page.PageSize, total);

        var items = await query
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(ct);

        return new PagedResult<T>(items, page.PageNumber, page.PageSize, total);
    }
}
