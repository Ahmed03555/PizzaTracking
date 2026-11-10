namespace PizzaTracking.Application.Features.Categories.Queries.GetCategories;

public sealed record CategoryDto(Guid Id, string Name, string? Description, int PizzaCount);
