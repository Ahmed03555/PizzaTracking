namespace PizzaTracking.Application.Features.Pizzas.Queries.GetPizzas;

/// <summary>Flat read model for menu lists (only the columns the UI needs).</summary>
public sealed record PizzaDto(
    Guid Id,
    string Name,
    string? Description,
    decimal Price,
    string? ImageUrl,
    bool IsAvailable,
    Guid CategoryId,
    string CategoryName);
