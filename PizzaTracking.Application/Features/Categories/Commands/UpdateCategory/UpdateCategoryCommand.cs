using System.Text.Json.Serialization;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Categories.Commands.UpdateCategory;

public sealed record UpdateCategoryCommand(string Name, string? Description, bool IsActive) : ICommand, IInvalidatesCache
{
    /// <summary>Taken from the route, not the body.</summary>
    [JsonIgnore]
    public Guid Id { get; init; }

    // A category rename changes pizza DTOs too (they show the category name).
    public IReadOnlyCollection<string> CacheTags => new[] { CacheKeys.Tags.Categories, CacheKeys.Tags.Pizzas };
}
