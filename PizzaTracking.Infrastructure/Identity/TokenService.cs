using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using PizzaTracking.Application.Common.Interfaces;

namespace PizzaTracking.Infrastructure.Identity;

/// <summary>
/// Creates short-lived JWT access tokens and opaque refresh tokens.
/// Singleton: the signing key and the token handler are created once.
/// </summary>
internal sealed class TokenService : ITokenService
{
    public const string DriverIdClaim = "driver_id";

    private readonly JwtOptions _options;
    private readonly TimeProvider _clock;
    private readonly SigningCredentials _credentials;
    private readonly JsonWebTokenHandler _handler = new();

    public TokenService(IOptions<JwtOptions> options, TimeProvider clock)
    {
        _options = options.Value;
        _clock = clock;
        _credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key)), SecurityAlgorithms.HmacSha256);
    }

    public AccessToken CreateAccessToken(UserIdentity user, Guid? driverId)
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(_options.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new("name", user.DisplayName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };
        claims.AddRange(user.Roles.Select(role => new Claim("role", role)));

        if (driverId is { } id)
            claims.Add(new Claim(DriverIdClaim, id.ToString()));

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = _credentials
        });

        return new AccessToken(token, expires);
    }

    public GeneratedRefreshToken CreateRefreshToken()
    {
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var expires = _clock.GetUtcNow().UtcDateTime.AddDays(_options.RefreshTokenDays);
        return new GeneratedRefreshToken(raw, HashRefreshToken(raw), expires);
    }

    /// <summary>SHA-256 → a DB leak never exposes usable refresh tokens.</summary>
    public string HashRefreshToken(string rawToken) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
}
