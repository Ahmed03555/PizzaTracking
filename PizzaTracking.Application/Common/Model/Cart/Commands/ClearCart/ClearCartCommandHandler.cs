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

namespace PizzaTracking.Application.Common.Model.Cart.Commands.ClearCart
{
    public class ClearCartCommandHandler : IRequestHandler<ClearCartCommand, Result>
    {
        private readonly IunitOfWork _uniteOfWork;
        private readonly ICurrentUser _currentUser;

        public ClearCartCommandHandler(IunitOfWork uniteOfWork, ICurrentUser currentUser)
        {
            _uniteOfWork=uniteOfWork;
            _currentUser=currentUser;
        }

        public async Task<Result> Handle(ClearCartCommand request, CancellationToken cancellationToken)
        {
            var nameId = _currentUser.UserId;

            var repoCart = await _uniteOfWork.GetRepository<Domain.Entities.Cart>().Query().IgnoreQueryFilters().Include(c => c.CartItems)
                .FirstOrDefaultAsync(c => c.UserId == nameId, cancellationToken);

            if (repoCart is null)
                return Result.Success();

            var itemsRepo = _uniteOfWork.GetRepository<CartItem>();
            foreach (var item in repoCart.CartItems.ToList())
                itemsRepo.Remove(item);

            repoCart.UpdatedAt = DateTime.UtcNow;

            await _uniteOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success();

        }
    }
}
