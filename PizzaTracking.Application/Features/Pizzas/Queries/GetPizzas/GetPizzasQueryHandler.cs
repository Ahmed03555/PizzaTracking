using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Common.Models;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Features.Pizzas.Queries.GetPizzas;

/// <summary>
/// Hottest public endpoint (menu). Performance tricks used:
/// 1. HybridCache (memory + Redis) per page/filter combination, 10 min TTL, tag-invalidated.
/// 2. AsNoTracking + Select projection → only 8 columns travel over the wire, no change tracker.
/// 3. Filters/sort match the covering index IX_Pizzas_IsDeleted_IsAvailable_Name.
/// 4. Category name comes from a JOIN in the same SQL (no N+1).
/// </summary>
internal sealed class GetPizzasQueryHandler(
    IApplicationDbContext db,
    ICacheService cache,
    IAssetUrlResolver assets) : IQueryHandler<GetPizzasQuery, PagedResult<PizzaDto>>
{
    public async Task<Result<PagedResult<PizzaDto>>> Handle(GetPizzasQuery request, CancellationToken cancellationToken)
    {
        var page = new PageRequest(request.PageNumber, request.PageSize);
        var key = CacheKeys.PizzaPage(request.Search, request.CategoryId, request.OnlyAvailable, page.PageNumber, page.PageSize);

        var result = await cache.GetOrCreateAsync(
            key,
            ct => LoadAsync(request, page, ct),
            TimeSpan.FromMinutes(1), // short on purpose: other replicas keep their own copy
            new[] { CacheKeys.Tags.Pizzas },
            cancellationToken);

        return result;
    }

    private async Task<PagedResult<PizzaDto>> LoadAsync(GetPizzasQuery request, PageRequest page, CancellationToken ct)
    {
        var query = db.Pizzas.AsNoTracking().Where(p => p.Category.IsActive); // soft-deleted rows are removed by the global query filter

        if (request.OnlyAvailable)
            query = query.Where(p => p.IsAvailable);

        if (request.CategoryId is { } categoryId)
            query = query.Where(p => p.CategoryId == categoryId);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            query = query.Where(p => p.Name.Contains(term) || (p.Description != null && p.Description.Contains(term)));
        }

        var paged = await query
            .OrderBy(p => p.Name) // deterministic order BEFORE Skip/Take
            .Select(p => new PizzaDto(
                p.Id, p.Name, p.Description, p.Price, p.ImageUrl, p.IsAvailable, p.CategoryId, p.Category.Name))
            .ToPagedResultAsync(page, ct);

        // Turn stored relative paths into CDN URLs (cheap, in memory, before caching).
        var items = paged.Items.Select(p => p with { ImageUrl = assets.Resolve(p.ImageUrl) }).ToList();
        return paged with { Items = items };
    }
}
