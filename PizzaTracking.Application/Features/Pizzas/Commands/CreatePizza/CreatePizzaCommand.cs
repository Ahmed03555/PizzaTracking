using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Pizzas.Commands.CreatePizza;

public sealed record CreatePizzaCommand(
    Guid CategoryId,
    string Name,
    string? Description,
    decimal Price,
    bool IsAvailable = true) : ICommand<Guid>, IInvalidatesCache
{
    public IReadOnlyCollection<string> CacheTags => new[] { CacheKeys.Tags.Pizzas, CacheKeys.Tags.Categories };
}
