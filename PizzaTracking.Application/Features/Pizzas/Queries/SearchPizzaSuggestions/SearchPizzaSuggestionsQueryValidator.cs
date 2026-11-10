using FluentValidation;

namespace PizzaTracking.Application.Features.Pizzas.Queries.SearchPizzaSuggestions;

internal sealed class SearchPizzaSuggestionsQueryValidator : AbstractValidator<SearchPizzaSuggestionsQuery>
{
    public SearchPizzaSuggestionsQueryValidator()
    {
        RuleFor(x => x.Term).NotEmpty().MinimumLength(2).MaximumLength(50);
        RuleFor(x => x.Limit).InclusiveBetween(1, 20);
    }
}
