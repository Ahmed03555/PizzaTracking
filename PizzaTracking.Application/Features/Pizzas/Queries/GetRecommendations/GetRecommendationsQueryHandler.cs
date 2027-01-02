using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Pizzas.Queries.GetPizzas;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;
using PizzaTracking.Domain.Insights;

namespace PizzaTracking.Application.Features.Pizzas.Queries.GetRecommendations;

/// <summary>"Often ordered together" from real order history.</summary>
internal sealed class GetRecommendationsQueryHandler(
    IApplicationDbContext db, ICacheService cache, IAssetUrlResolver assets, TimeProvider clock)
    : IQueryHandler<GetRecommendationsQuery, IReadOnlyList<PizzaDto>>
{
    private const int Limit = 4;

    public async Task<Result<IReadOnlyList<PizzaDto>>> Handle(GetRecommendationsQuery request, CancellationToken ct)
    {
        if (!await db.Pizzas.AnyAsync(p => p.Id == request.PizzaId, ct))
            return PizzaErrors.NotFound; // before caching: random ids must not fill the cache

        var list = await cache.GetOrCreateAsync<IReadOnlyList<PizzaDto>>(
            $"pizzas:reco:{request.PizzaId}", t => LoadAsync(request.PizzaId, t),
            TimeSpan.FromMinutes(5), new[] { CacheKeys.Tags.Pizzas }, ct);
        return Result.Success(list);
    }

    private async Task<IReadOnlyList<PizzaDto>> LoadAsync(Guid id, CancellationToken ct)
    {
        var since = clock.GetUtcNow().UtcDateTime.AddDays(-90);
        var ranked = await db.OrderItems.AsNoTracking()
            .Where(i => i.PizzaId != id && i.Order.CreatedAt >= since &&
                        i.Order.OrderItems.Any(x => x.PizzaId == id))
            .GroupBy(i => i.PizzaId)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .Take(Limit * 3)
            .ToListAsync(ct);

        var pizzas = await db.Pizzas.AsNoTracking()
            .Where(p => ranked.Contains(p.Id) && p.IsAvailable && p.Category.IsActive)
            .Select(p => new PizzaDto(p.Id, p.Name, p.Description, p.Price, p.ImageUrl, p.IsAvailable, p.CategoryId, p.Category.Name))
            .ToListAsync(ct);

        return pizzas.OrderBy(p => ranked.IndexOf(p.Id)).Take(Limit)
            .Select(p => p with { ImageUrl = assets.Resolve(p.ImageUrl) }).ToList();
    }
}
