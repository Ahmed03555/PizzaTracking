using FluentValidation;
using PizzaTracking.Application.Features.Auth.Common;

namespace PizzaTracking.Application.Features.Drivers.Commands.CreateDriver;

internal sealed class CreateDriverCommandValidator : AbstractValidator<CreateDriverCommand>
{
    public CreateDriverCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).StrongPassword();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PhoneNumber).MaximumLength(20);
        RuleFor(x => x.VehicleInfo).MaximumLength(200);
    }
}
