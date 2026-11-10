namespace PizzaTracking.Domain.Common;

/// <summary>
/// Result pattern: every command/query returns Result or Result&lt;T&gt; instead of throwing
/// for expected failures (validation, not found, invalid transition...).
/// </summary>
public class Result
{
    private static readonly Result SuccessInstance = new(true, Array.Empty<Error>());

    protected Result(bool isSuccess, IReadOnlyList<Error> errors)
    {
        if (isSuccess && errors.Count > 0)
            throw new InvalidOperationException("A successful result cannot have errors.");

        if (!isSuccess && errors.Count == 0)
            throw new InvalidOperationException("A failed result must have at least one error.");

        IsSuccess = isSuccess;
        Errors = errors;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public IReadOnlyList<Error> Errors { get; }

    /// <summary>First error (the "main" reason). <see cref="Error.None"/> when successful.</summary>
    public Error Error => Errors.Count > 0 ? Errors[0] : Error.None;

    // Success has no state, so one cached instance avoids an allocation per call.
    public static Result Success() => SuccessInstance;
    public static Result Failure(Error error) => new(false, new[] { error });
    public static Result Failure(IReadOnlyList<Error> errors) => new(false, errors);

    public static Result<T> Success<T>(T value) => Result<T>.Success(value);
    public static Result<T> Failure<T>(Error error) => Result<T>.Failure(error);

    public static implicit operator Result(Error error) => Failure(error);
}

/// <summary>Result that carries a value on success.</summary>
public class Result<T> : Result
{
    private readonly T? _value;

    private Result(T? value, bool isSuccess, IReadOnlyList<Error> errors)
        : base(isSuccess, errors)
    {
        _value = value;
    }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot access the value of a failed result.");

    public static Result<T> Success(T value) => new(value, true, Array.Empty<Error>());
    public new static Result<T> Failure(Error error) => new(default, false, new[] { error });
    public new static Result<T> Failure(IReadOnlyList<Error> errors) => new(default, false, errors);

    // Lets handlers write "return dto;" or "return OrderErrors.NotFound;" - less noise, cleaner code.
    public static implicit operator Result<T>(T value) => Success(value);
    public static implicit operator Result<T>(Error error) => Failure(error);
}
