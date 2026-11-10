using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Common.Models;

namespace PizzaTracking.Application.Features.Pizzas.Queries.GetPizzas;

/// <summary>Paged + filtered menu (docs §44).</summary>
public sealed record GetPizzasQuery(
    string? Search,
    Guid? CategoryId,
    bool OnlyAvailable = true,
    int? PageNumber = 1,
    int? PageSize = PageRequest.DefaultPageSize) : IQuery<PagedResult<PizzaDto>>;
