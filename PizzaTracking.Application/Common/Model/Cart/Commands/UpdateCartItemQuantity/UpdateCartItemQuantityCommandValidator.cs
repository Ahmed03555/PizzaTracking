using FluentValidation;
using PizzaTracking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application.Common.Model.Cart.Commands.UpdateCartItemQuantity
{
    public sealed class UpdateCartItemQuantityCommandValidator : AbstractValidator<UpdateCartItemQuantityCommand>
    {
        public UpdateCartItemQuantityCommandValidator()
        {
            RuleFor(uc => uc.ItemId).NotEmpty();
            RuleFor(uc => uc.Quantity).NotEmpty().InclusiveBetween(1, CartLimits.MaxQuantityPerItem);
        }
    }
}
