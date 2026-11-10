using System.Reflection;
using FluentValidation;
using MediatR;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Common.Behaviors;

/// <summary>
/// Runs every FluentValidation validator of the request BEFORE the handler.
/// Invalid input never reaches the database and is returned as a failed Result
/// (Result pattern - no exceptions for expected validation failures).
/// </summary>
internal sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    // Built once per closed generic type (static) → reflection cost paid only on first use.
    private static readonly Func<IReadOnlyList<Error>, TResponse> CreateFailure = BuildFailureFactory();

    private readonly IValidator<TRequest>[] _validators = validators.ToArray();

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (_validators.Length == 0)
            return await next();

        // Independent validators run in parallel (each gets its own context → thread-safe).
        var results = await Task.WhenAll(_validators.Select(v => v.ValidateAsync(request, cancellationToken)));

        var errors = results
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .Select(f => Error.Validation(f.PropertyName, f.ErrorMessage))
            .Distinct()
            .ToArray();

        return errors.Length == 0 ? await next() : CreateFailure(errors);
    }

    private static Func<IReadOnlyList<Error>, TResponse> BuildFailureFactory()
    {
        if (typeof(TResponse) == typeof(Result))
            return errors => (TResponse)Result.Failure(errors);

        // TResponse is Result<T> → call Result<T>.Failure(IReadOnlyList<Error>)
        var method = typeof(TResponse).GetMethod(
            nameof(Result.Failure),
            BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly,
            new[] { typeof(IReadOnlyList<Error>) })
            ?? throw new InvalidOperationException($"{typeof(TResponse).Name} has no Failure(errors) factory.");

        return errors => (TResponse)method.Invoke(null, new object[] { errors })!;
    }
}
