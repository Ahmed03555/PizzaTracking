using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Categories.Commands.CreateCategory;

/// <summary>Admin creates a menu category. Returns the new id.</summary>
public sealed record CreateCategoryCommand(string Name, string? Description) : ICommand<Guid>, IInvalidatesCache
{
    public IReadOnlyCollection<string> CacheTags => new[] { CacheKeys.Tags.Categories };
}
