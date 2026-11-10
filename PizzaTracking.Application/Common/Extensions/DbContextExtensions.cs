using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Common.Extensions;

public static class DbContextExtensions
{
    /// <summary>
    /// SaveChanges that turns an optimistic-concurrency clash (RowVersion changed)
    /// into a failed Result (→ HTTP 409) instead of an exception bubbling up.
    /// </summary>
    public static async Task<Result> SaveChangesWithConcurrencyAsync(
        this IApplicationDbContext db,
        Error conflictError,
        CancellationToken ct = default)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            return conflictError;
        }
    }
}
