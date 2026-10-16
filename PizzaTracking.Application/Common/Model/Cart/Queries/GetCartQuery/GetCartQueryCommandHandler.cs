using MediatR;
using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Model.Cart.Comman;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application.Common.Model.Cart.Queries.GetCartQuery
{
    public class GetCartQueryCommandHandler : IRequestHandler<GetCartQueryCommand, Result<CartDto>>
    {
        private readonly IunitOfWork _unitOfWork;
        private readonly ICurrentUser _currentUser;

        public GetCartQueryCommandHandler(IunitOfWork unitOfWork, ICurrentUser currentUser)
        {
            _unitOfWork=unitOfWork;
            _currentUser=currentUser;
        }

        public async Task<Result<CartDto>> Handle(GetCartQueryCommand request, CancellationToken cancellationToken)
        {
            var userId = _currentUser.UserId;
            var cart = await _unitOfWork.GetRepository<Domain.Entities.Cart>().Query().AsNoTracking().Where(i => i.UserId ==userId)
                .Select(c => new CartDto
                (
                    c.Id,
                    c.CartItems.Select(i => new CartItemsDto
                    (
                        i.Id,
                        i.PizzaId,
                        i.Quantity,
                        i.Pizza.ImageUrl,
                        i.Pizza.Price,
                        i.Quantity * i.Pizza.Price
                    )).ToList()
                )).FirstOrDefaultAsync(cancellationToken);

            return Result<CartDto>.Success(cart ?? new CartDto(Guid.Empty, []));
        }
    }
}
