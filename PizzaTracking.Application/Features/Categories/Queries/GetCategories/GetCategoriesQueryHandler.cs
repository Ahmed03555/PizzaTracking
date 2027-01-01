using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Features.Categories.Queries.GetCategories;

/// <summary>
/// Read-heavy, rarely changes → cached (L1 memory + Redis) for 30 min,
/// invalidated by tag whenever an admin edits categories.
/// </summary>
internal sealed class GetCategoriesQueryHandler(IApplicationDbContext db, ICacheService cache)
    : IQueryHandler<GetCategoriesQuery, IReadOnlyList<CategoryDto>>
{
    public async Task<Result<IReadOnlyList<CategoryDto>>> Handle(GetCategoriesQuery request, CancellationToken cancellationToken)
    {
        var categories = await cache.GetOrCreateAsync<IReadOnlyList<CategoryDto>>(
            CacheKeys.CategoryList,
            async ct => await db.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                // Projection: only the needed columns + a COUNT subquery (one SQL statement, no N+1).
                .Select(c => new CategoryDto(c.Id, c.Name, c.Description, c.Pizzas.Count(p => !p.IsDeleted)))
                .ToListAsync(ct),
            TimeSpan.FromMinutes(1), // short on purpose: other replicas keep their own copy
            new[] { CacheKeys.Tags.Categories },
            cancellationToken);

        return Result.Success(categories);
    }
}
