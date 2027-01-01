using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Pizzas.Queries.GetPizzas;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Pizzas.Queries.GetPizzaById;

internal sealed class GetPizzaByIdQueryHandler(
    IApplicationDbContext db,
    ICacheService cache,
    IAssetUrlResolver assets) : IQueryHandler<GetPizzaByIdQuery, PizzaDto>
{
    public async Task<Result<PizzaDto>> Handle(GetPizzaByIdQuery request, CancellationToken cancellationToken)
    {
        var pizza = await cache.GetOrCreateAsync(
            CacheKeys.PizzaById(request.Id),
            async ct =>
            {
                var dto = await db.Pizzas
                    .AsNoTracking()
                    .Where(p => p.Id == request.Id)
                    .Select(p => new PizzaDto(
                        p.Id, p.Name, p.Description, p.Price, p.ImageUrl, p.IsAvailable, p.CategoryId, p.Category.Name))
                    .FirstOrDefaultAsync(ct);

                return dto is null ? null : dto with { ImageUrl = assets.Resolve(dto.ImageUrl) };
            },
            TimeSpan.FromMinutes(1), // short on purpose: other replicas keep their own copy
            new[] { CacheKeys.Tags.Pizzas },
            cancellationToken);

        return pizza is null ? PizzaErrors.NotFound : pizza;
    }
}
