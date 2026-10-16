using FluentValidation;
using PizzaTracking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application.Common.Model.Cart.Commands.AddItemToCart
{
    public class AddItemToCartCommandValidation: AbstractValidator<AddItemToCartCommand>
    {
        public AddItemToCartCommandValidation()
        {
            RuleFor(a => a.PizzaId).NotEmpty()
                .WithMessage("Pizza Id is require");

            RuleFor(a => a.Quantity)
                .NotEmpty().InclusiveBetween(1, CartLimits.MaxQuantityPerItem);
        }
    }
}
