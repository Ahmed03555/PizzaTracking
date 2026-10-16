using MediatR;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PizzaTracking.Domain.Errors;
using Microsoft.EntityFrameworkCore;


namespace PizzaTracking.Application.Common.Model.Cart.Commands.AddItemToCart
{
    public class AddItemToCartCommandHandler : IRequestHandler<AddItemToCartCommand, Result>
    {
        private readonly IunitOfWork _unitOfWork;
        private readonly ICurrentUser _currentUser;

        public AddItemToCartCommandHandler(IunitOfWork unitOfWork, ICurrentUser currentUser)
        {
            _unitOfWork=unitOfWork;
            _currentUser=currentUser;
        }

        public async Task<Result> Handle(AddItemToCartCommand request, CancellationToken cancellationToken)
        {
            var nameId = _currentUser.UserId;

            var pizza = await _unitOfWork.GetRepository<Pizza>().GetById(request.PizzaId, cancellationToken);
            if (pizza is null)
                return Result.Failuer(PizzaErrors.NotFound);

            if (!pizza.IsAvailable)
                return Result.Failuer(PizzaErrors.NotAvailable);

            var cartRepo = _unitOfWork.GetRepository<Domain.Entities.Cart>();
            var itemsRepo = _unitOfWork.GetRepository<CartItem>();]

            var cart = await cartRepo.Query().FirstOrDefaultAsync(c => c.UserId == nameId,cancellationToken);

            if(cart is null)
            {
                cart = new Domain.Entities.Cart { UserId = nameId };
                await cartRepo.AddAsync(cart, cancellationToken);
            }

            var items = cart.CartItems.FirstOrDefault(i => i.PizzaId == request.PizzaId);

            if(items is null)
            {
                await itemsRepo.AddAsync(new CartItem {
                    CartId = cart.Id,
                    Quantity = request.Quantity,
                    PizzaId = pizza.Id,

                }, cancellationToken);
            }
            else
            {
                var newQuantity = items.Quantity + request.Quantity;

                if (newQuantity > CartLimits.MaxQuantityPerItem)
                    return Result.Failuer(CartErrors.MaxQuantityExceeded);

                items.Quantity = newQuantity;
            }
            cart.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
    }
    }
}
