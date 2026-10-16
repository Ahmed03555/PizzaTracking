using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore.Metadata;
using PizzaTracking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application.Common.Model.Cart.Commands.UpdateCartItemQuantity
{
    public sealed record UpdateCartItemQuantityCommand(Guid ItemId, int Quantity): IRequest<Result>;
    
    
}
