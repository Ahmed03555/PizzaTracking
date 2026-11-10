using FluentValidation;
using CartEntity = PizzaTracking.Domain.Entities.Cart;

namespace PizzaTracking.Application.Features.Cart.Commands.AddCartItem;

internal sealed class AddCartItemCommandValidator : AbstractValidator<AddCartItemCommand>
{
    public AddCartItemCommandValidator()
    {
        RuleFor(x => x.PizzaId).NotEmpty();
        RuleFor(x => x.Quantity).InclusiveBetween(1, CartEntity.MaxQuantityPerLine);
    }
}
