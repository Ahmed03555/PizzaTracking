using MediatR;
using Microsoft.EntityFrameworkCore;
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

namespace PizzaTracking.Application.Common.Model.Cart.Commands.UpdateCartItemQuantity
{
    public class UpdateCartItemQuantityCommandHandler : IRequestHandler<UpdateCartItemQuantityCommand, Result>
    {
        private readonly IunitOfWork _uniteOfWork;
        private readonly ICurrentUser _currentUser;

        public UpdateCartItemQuantityCommandHandler(IunitOfWork uniteOfWork, ICurrentUser currentUser)
        {
            _uniteOfWork=uniteOfWork;
            _currentUser=currentUser;
        }

        public async Task<Result> Handle(UpdateCartItemQuantityCommand request, CancellationToken cancellationToken)
        {
            var nameId = _currentUser.UserId;

            var cartItems = await _uniteOfWork.GetRepository<CartItem>().Query().Include(ci => ci.Cart).FirstOrDefaultAsync(ci => ci.Id == request.ItemId &&
            ci.Cart.UserId == nameId);

            if (cartItems is null)
                return Result.Failuer(CartErrors.ItemNotFound);
            cartItems.Quantity = request.Quantity;

            cartItems.Cart.UpdatedAt = DateTime.UtcNow;

            await _uniteOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success();

        }
    }
}
