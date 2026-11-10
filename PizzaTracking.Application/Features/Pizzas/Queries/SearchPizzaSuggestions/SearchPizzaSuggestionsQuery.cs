using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Pizzas.Queries.SearchPizzaSuggestions;

/// <summary>
/// Autocomplete endpoint. The frontend calls it with a 300 ms DEBOUNCE, so typing
/// "margherita" sends 1 request instead of 10.
/// </summary>
public sealed record SearchPizzaSuggestionsQuery(string Term, int Limit = 8) : IQuery<IReadOnlyList<PizzaSuggestionDto>>;

public sealed record PizzaSuggestionDto(Guid Id, string Name);
