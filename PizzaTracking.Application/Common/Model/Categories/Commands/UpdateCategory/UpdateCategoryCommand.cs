using MediatR;
using PizzaTracking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application.Common.Model.Categories.Commands.UpdateCategory
{
    public sealed record UpdateCategoryCommand(Guid Id, string? Name, string? Description, bool? IsActive) : IRequest<Result<Guid>>;
    
}
