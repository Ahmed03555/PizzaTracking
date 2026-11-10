using System.Text.Json.Serialization;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Pizzas.Commands.UpdatePizza;

public sealed record UpdatePizzaCommand(
    Guid CategoryId,
    string Name,
    string? Description,
    decimal Price,
    bool IsAvailable) : ICommand, IInvalidatesCache
{
    [JsonIgnore]
    public Guid Id { get; init; }

    public IReadOnlyCollection<string> CacheTags => new[] { CacheKeys.Tags.Pizzas, CacheKeys.Tags.Categories };
}
