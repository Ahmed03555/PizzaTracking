namespace PizzaTracking.Application.Common.Interfaces;

public sealed record AccessToken(string Token, DateTime ExpiresAt);

public sealed record GeneratedRefreshToken(string RawToken, string TokenHash, DateTime ExpiresAt);

public interface ITokenService
{
    AccessToken CreateAccessToken(UserIdentity user, Guid? driverId);

    /// <summary>Random opaque token. Only the SHA-256 hash is stored in the database.</summary>
    GeneratedRefreshToken CreateRefreshToken();

    string HashRefreshToken(string rawToken);
}
