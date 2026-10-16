using PizzaTracking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Domain.Errors
{
    public static class CartErrors
    {
        public static readonly Error MaxQuantityExceeded = Error.Validation
            ("Cart.MaxQuantityExceeded", $"Quantity per item cannot exceed {CartLimits.MaxQuantityPerItem}.");

        public static readonly Error ItemNotFound = Error.NotFound("Cart.ItemNotFound", "Cart items is not found");
    }
}
