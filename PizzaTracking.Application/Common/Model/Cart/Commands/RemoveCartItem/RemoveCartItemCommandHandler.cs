using MediatR;
using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Errors;
using PizzaTracking.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application.Common.Model.Cart.Commands.RemoveCartItem
{
    public class RemoveCartItemCommandHandler : IRequestHandler<RemoveCartItemCommand, Result>
    {
        private readonly IunitOfWork _uniteOfWork;
        private readonly ICurrentUser _currentUser;

        public RemoveCartItemCommandHandler(IunitOfWork uniteOfWork, ICurrentUser currentUser)
        {
            _uniteOfWork=uniteOfWork;
            _currentUser=currentUser;
        }

        public async Task<Result> Handle(RemoveCartItemCommand request, CancellationToken cancellationToken)
        {
            var nameId = _currentUser.UserId;

            var cartItemRepo = _uniteOfWork.GetRepository<CartItem>();
            var cartItems = await cartItemRepo.Query().Include(i => i.Cart)
                .FirstOrDefaultAsync(ci => ci.Id == request.ItemId && ci.Cart.UserId == nameId, cancellationToken);

            if (cartItems is null)
                return Result.Failuer(CartErrors.ItemNotFound);

            cartItemRepo.Remove(cartItems);
            cartItems.Cart.UpdatedAt = DateTime.UtcNow;
            await _uniteOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
    }
}
