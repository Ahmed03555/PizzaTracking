namespace PizzaTracking.Domain.Common;

/// <summary>
/// Category of a failure. The WebAPI layer maps every value to one HTTP status code,
/// so handlers never need to know about HTTP.
/// </summary>
public enum ErrorType
{
    None = 0,
    Failure = 1,      // 500 - unexpected
    Validation = 2,   // 400 - bad input
    NotFound = 3,     // 404 - missing (or not yours)
    Conflict = 4,     // 409 - business rule / concurrency
    Forbidden = 5,    // 403 - authenticated but not allowed
    Unauthorized = 6  // 401 - bad credentials / token
}
