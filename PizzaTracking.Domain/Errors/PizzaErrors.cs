using PizzaTracking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Domain.Errors
{
    public static class PizzaErrors
    {
        public static readonly Error NameRequired = Error.Validation("Pizza.Name.Required", "Pizza name is required.");
        public static readonly Error NotFound = Error.NotFound("Pizza.NotFound", "Pizza not found.");
        public static readonly Error PriceInvalid = Error.Validation("Pizza.Price.Invalid", "Pizza price is invalid.");
        public static readonly Error NotAvailable = Error.Conflict("Pizza.NotAvailable", "Pizza is not available.");
    }
}
