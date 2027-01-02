using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Auth.Common;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Auth.Commands.RefreshToken;

/// <summary>
/// Rotation + reuse detection (docs §18.4): if an already-revoked token is presented,
/// somebody stole it → revoke EVERY active token of that user.
/// </summary>
internal sealed class RefreshTokenCommandHandler(
    IApplicationDbContext db,
    IIdentityService identity,
    ITokenService tokens,
    TimeProvider clock) : ICommandHandler<RefreshTokenCommand, AuthResponse>
{
    public async Task<Result<AuthResponse>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return AuthErrors.InvalidRefreshToken;

        var now = clock.GetUtcNow().UtcDateTime;
        var hash = tokens.HashRefreshToken(request.RefreshToken);

        // Indexed lookup (unique index on TokenHash).
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
        if (stored is null)
            return AuthErrors.InvalidRefreshToken;

        if (stored.RevokedAt is not null)
        {
            await db.RefreshTokens
                .Where(t => t.UserId == stored.UserId && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, (DateTime?)now), cancellationToken);
            return AuthErrors.InvalidRefreshToken;
        }

        if (stored.ExpiresAt <= now)
            return AuthErrors.InvalidRefreshToken;

        var user = await identity.FindByIdAsync(stored.UserId, cancellationToken);
        if (user is null)
            return AuthErrors.InvalidRefreshToken;

        // Atomic compare-and-swap: only ONE of two parallel requests can consume this token.
        var consumed = await db.RefreshTokens
            .Where(t => t.Id == stored.Id && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, (DateTime?)now), cancellationToken);
        if (consumed == 0)
            return AuthErrors.InvalidRefreshToken;

        return await AuthSessionIssuer.IssueAsync(db, tokens, user, now, request.IpAddress, cancellationToken, stored);
    }
}
