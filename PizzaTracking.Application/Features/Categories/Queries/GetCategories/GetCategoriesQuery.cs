using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Categories.Queries.GetCategories;

public sealed record GetCategoriesQuery : IQuery<IReadOnlyList<CategoryDto>>;
