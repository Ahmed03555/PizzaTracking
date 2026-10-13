using MediatR;
using PizzaTracking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application.Common.Model.Categories.Commands.CreateCategory
{
    public sealed record CreateCategoryCommand(string Name,string? Description) : IRequest<Result<Guid>>;
}
