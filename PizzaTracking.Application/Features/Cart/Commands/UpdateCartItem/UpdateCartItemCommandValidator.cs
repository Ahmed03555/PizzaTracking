using FluentValidation;
using CartEntity = PizzaTracking.Domain.Entities.Cart;

namespace PizzaTracking.Application.Features.Cart.Commands.UpdateCartItem;

internal sealed class UpdateCartItemCommandValidator : AbstractValidator<UpdateCartItemCommand>
{
    public UpdateCartItemCommandValidator()
    {
        RuleFor(x => x.ItemId).NotEmpty();
        RuleFor(x => x.Quantity).InclusiveBetween(1, CartEntity.MaxQuantityPerLine);
    }
}
