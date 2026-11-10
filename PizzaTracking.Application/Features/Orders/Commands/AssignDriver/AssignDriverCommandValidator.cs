using FluentValidation;

namespace PizzaTracking.Application.Features.Orders.Commands.AssignDriver;

internal sealed class AssignDriverCommandValidator : AbstractValidator<AssignDriverCommand>
{
    public AssignDriverCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.DriverId).NotEmpty();
    }
}
