using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Domain.enums
{
    public enum DeliveryStatus
    {
        Assigned = 0,
        Accepted = 1,
        InTransit = 2,
        Completed = 3,
        Cancelled = 4
    }
}
