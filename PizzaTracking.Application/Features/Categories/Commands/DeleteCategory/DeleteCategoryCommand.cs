using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Categories.Commands.DeleteCategory;

public sealed record DeleteCategoryCommand(Guid Id) : ICommand, IInvalidatesCache
{
    public IReadOnlyCollection<string> CacheTags => new[] { CacheKeys.Tags.Categories };
}
