using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application.Common.Model.Categories.Common
{
    public record CategoryDto

         (Guid Id,
          string Name,
          string? Description,
          bool IsActive);

    }

