using FluentValidation;
using MediatR;
using PizzaTracking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace PizzaTracking.Application.Common.Behaviors
{
    public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull where TResponse : Result
    {
        private readonly IEnumerable<IValidator<TRequest>> _validators;

        public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
        {
            _validators=validators;
        }

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            if (!_validators.Any())
                return await next();

            var context = new ValidationContext<TRequest>(request);

            var result = await Task.WhenAll(_validators.Select(v => v.ValidateAsync(context, cancellationToken)));

            var errors = result.SelectMany(f => f.Errors)
                .Where(f => f is not null)
                .Select(f => Domain.Common.Error.Validation(f.PropertyName, f.ErrorMessage))
                .Distinct()
                .ToList();

            if (errors.Count == 0)
                return await next();

            return CreateFailuer(errors);
        }

        private static TResponse CreateFailuer(IReadOnlyList<Domain.Common.Error> errors)
        {
            if (typeof(TResponse) == typeof(Result))
                return (TResponse)Result.Failuer(errors);

            var valuType = typeof(TResponse).GetGenericArguments()[0];
            var faliuer = typeof(Result<>).MakeGenericType(valuType)
                .GetMethod(nameof(Result.Failuer), [typeof(IReadOnlyList<Domain.Common.Error>)])!
                .Invoke(null, [errors]);

            return (TResponse)faliuer!;
        }
    }
}
