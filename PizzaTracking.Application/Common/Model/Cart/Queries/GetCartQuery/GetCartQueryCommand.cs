using MediatR;
using PizzaTracking.Application.Common.Model.Cart.Comman;
using PizzaTracking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application.Common.Model.Cart.Queries.GetCartQuery
{
    public sealed record GetCartQueryCommand() : IRequest<Result<CartDto>>;
}
