using MediatR;
using PizzaTracking.Application.Common.Model.Categories.Common;
using PizzaTracking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application.Common.Model.Categories.Queries.GetCategoryById
{
    public sealed record GetCategoryByIdCommend(Guid Id) : IRequest<Result<CategoryDto>>;
    
    
}
