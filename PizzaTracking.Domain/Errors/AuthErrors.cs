using PizzaTracking.Domain.Common;

namespace PizzaTracking.Domain.Errors;

public static class AuthErrors
{
    // Same message for wrong email OR wrong password → do not reveal which one is wrong.
    public static readonly Error InvalidCredentials = Error.Unauthorized("Auth.InvalidCredentials", "Invalid email or password.");
    public static readonly Error EmailTaken = Error.Conflict("Auth.EmailTaken", "Email is already registered.");
    public static readonly Error InvalidRefreshToken = Error.Unauthorized("Auth.InvalidRefreshToken", "Refresh token is invalid or expired.");
    public static readonly Error LockedOut = Error.Forbidden("Auth.LockedOut", "Account is temporarily locked. Try again later.");

    public static Error RegistrationFailed(string details) => Error.Validation("Auth.RegistrationFailed", details);
}
