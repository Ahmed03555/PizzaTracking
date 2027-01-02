using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Features.Pizzas.Queries.SearchPizzaSuggestions;

/// <summary>
/// Uses StartsWith → SQL "LIKE 'term%'" which can SEEK the Name index
/// (Contains → '%term%' would scan). Returns only Id + Name. Cached 5 min.
/// </summary>
internal sealed class SearchPizzaSuggestionsQueryHandler(IApplicationDbContext db, ICacheService cache)
    : IQueryHandler<SearchPizzaSuggestionsQuery, IReadOnlyList<PizzaSuggestionDto>>
{
    public async Task<Result<IReadOnlyList<PizzaSuggestionDto>>> Handle(
        SearchPizzaSuggestionsQuery request, CancellationToken cancellationToken)
    {
        var term = request.Term.Trim();

        var suggestions = await cache.GetOrCreateAsync<IReadOnlyList<PizzaSuggestionDto>>(
            CacheKeys.PizzaSuggestions(term, request.Limit),
            async ct => await db.Pizzas
                .AsNoTracking()
                .Where(p => p.IsAvailable && p.Category.IsActive && p.Name.StartsWith(term))
                .OrderBy(p => p.Name)
                .Take(request.Limit)
                .Select(p => new PizzaSuggestionDto(p.Id, p.Name))
                .ToListAsync(ct),
            TimeSpan.FromMinutes(1), // short on purpose: other replicas keep their own copy
            new[] { CacheKeys.Tags.Pizzas },
            cancellationToken);

        return Result.Success(suggestions);
    }
}
