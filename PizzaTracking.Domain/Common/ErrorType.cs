using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Domain.Common
{
    public enum ErrorType
    {
        None = 0,
        Failure = 1,
        Validation = 2,
        Notfound = 3,
        conflict = 4,
        forbidden = 5,
    }
}
