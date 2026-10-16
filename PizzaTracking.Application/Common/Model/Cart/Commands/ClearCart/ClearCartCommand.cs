using MediatR;
using PizzaTracking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application.Common.Model.Cart.Commands.ClearCart
{
    public sealed record ClearCartCommand() : IRequest<Result>;

}
