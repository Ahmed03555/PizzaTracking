namespace PizzaTracking.Domain.Common;

/// <summary>
/// Immutable description of a failure (Result pattern).
/// Errors are returned, not thrown, so the happy path and the failure path are both explicit
/// and we avoid the cost of exceptions for expected business failures.
/// </summary>
public sealed record Error(string Code, string Message, ErrorType Type)
{
    /// <summary>Represents "no error". Static so it is allocated once.</summary>
    public static readonly Error None = new(string.Empty, string.Empty, ErrorType.None);

    public static Error Failure(string code, string message) => new(code, message, ErrorType.Failure);
    public static Error Validation(string code, string message) => new(code, message, ErrorType.Validation);
    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);
    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);
    public static Error Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden);
    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);
}
