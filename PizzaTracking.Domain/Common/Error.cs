using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Domain.Common
{
    public sealed record class Error(string Code, string Message, ErrorType Type)
    {
        public static readonly Error None = new(string.Empty,string.Empty, ErrorType.None);

        public static Error Failure(string code, string message) => new(code, message, ErrorType.Failure);
        public static Error Validation(string code, string message) => new(code, message, ErrorType.Validation);
        public static Error NotFound(string code, string message) => new(code, message, ErrorType.Notfound);
        public static Error Conflict(string code, string message) => new(code, message, ErrorType.conflict);
        public static Error Forbidden(string code, string message) => new(code, message, ErrorType.forbidden);
    }
}
