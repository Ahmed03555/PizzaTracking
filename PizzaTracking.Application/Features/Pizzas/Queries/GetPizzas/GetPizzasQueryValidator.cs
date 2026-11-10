using FluentValidation;

namespace PizzaTracking.Application.Features.Pizzas.Queries.GetPizzas;

internal sealed class GetPizzasQueryValidator : AbstractValidator<GetPizzasQuery>
{
    public GetPizzasQueryValidator()
    {
        // Limit search length → protects the DB from huge LIKE patterns.
        RuleFor(x => x.Search).MaximumLength(100);
        RuleFor(x => x.PageNumber).GreaterThan(0).When(x => x.PageNumber.HasValue);
    }
}
