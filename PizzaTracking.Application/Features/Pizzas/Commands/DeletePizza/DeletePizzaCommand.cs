using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Pizzas.Commands.DeletePizza;

/// <summary>Soft delete → historical orders that reference the pizza stay valid.</summary>
public sealed record DeletePizzaCommand(Guid Id) : ICommand, IInvalidatesCache
{
    public IReadOnlyCollection<string> CacheTags => new[] { CacheKeys.Tags.Pizzas, CacheKeys.Tags.Categories };
}
