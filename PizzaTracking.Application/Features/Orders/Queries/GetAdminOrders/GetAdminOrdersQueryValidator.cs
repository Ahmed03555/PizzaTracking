using FluentValidation;

namespace PizzaTracking.Application.Features.Orders.Queries.GetAdminOrders;

internal sealed class GetAdminOrdersQueryValidator : AbstractValidator<GetAdminOrdersQuery>
{
    public GetAdminOrdersQueryValidator()
    {
        RuleFor(x => x.Search).MaximumLength(50);
        RuleFor(x => x)
            .Must(x => x.FromDate is null || x.ToDate is null || x.FromDate <= x.ToDate)
            .WithName("DateRange")
            .WithMessage("FromDate must be before ToDate.");
    }
}
