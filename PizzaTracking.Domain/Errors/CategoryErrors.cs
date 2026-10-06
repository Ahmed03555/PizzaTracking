using PizzaTracking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Domain.Errors
{
    public static class CategoryErrors
    {
        public static readonly Error NameRequired = Error.Validation("Category.Name.Required", "Category name is required.");

        public static readonly Error NotFound = Error.NotFound("Category.NotFound", "Category not found.");
    }
}
