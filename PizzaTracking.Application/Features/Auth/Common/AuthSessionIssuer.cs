using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Domain.Entities;

namespace PizzaTracking.Application.Features.Auth.Common;

/// <summary>
/// Issues an access + refresh token pair. Shared by Register / Login / Refresh so the
/// token logic is written once (DRY). Only the HASH of the refresh token is stored.
/// </summary>
internal static class AuthSessionIssuer
{
    public static async Task<AuthResponse> IssueAsync(
        IApplicationDbContext db,
        ITokenService tokens,
        UserIdentity user,
        DateTime nowUtc,
        string? ipAddress,
        CancellationToken ct,
        RefreshToken? replacedToken = null)
    {
        Guid? driverId = null;
        if (user.Roles.Contains(Roles.Driver))
        {
            driverId = await db.Drivers
                .AsNoTracking()
                .Where(d => d.UserId == user.Id)
                .Select(d => (Guid?)d.Id)
                .FirstOrDefaultAsync(ct);
        }

        var access = tokens.CreateAccessToken(user, driverId);
        var refresh = tokens.CreateRefreshToken();

        if (replacedToken is not null)
        {
            // Rotation: the old token can never be used again.
            replacedToken.RevokedAt = nowUtc;
            replacedToken.ReplacedByTokenHash = refresh.TokenHash;
        }

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refresh.TokenHash,
            CreatedAt = nowUtc,
            ExpiresAt = refresh.ExpiresAt,
            CreatedByIp = ipAddress
        });

        await db.SaveChangesAsync(ct);

        return new AuthResponse(
            user.Id, user.Email, user.DisplayName, user.Roles,
            access.Token, access.ExpiresAt, refresh.RawToken, refresh.ExpiresAt);
    }
}
