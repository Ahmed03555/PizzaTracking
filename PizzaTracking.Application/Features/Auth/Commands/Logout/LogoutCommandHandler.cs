using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Features.Auth.Commands.Logout;

internal sealed class LogoutCommandHandler(
    IApplicationDbContext db,
    ITokenService tokens,
    ICurrentUser user,
    TimeProvider clock) : ICommandHandler<LogoutCommand>
{
    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var hash = tokens.HashRefreshToken(request.RefreshToken);
        var now = clock.GetUtcNow().UtcDateTime;
        var userId = user.RequiredUserId;

        // Single UPDATE; the owner filter stops anyone from revoking other users' tokens.
        await db.RefreshTokens
            .Where(t => t.TokenHash == hash && t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, (DateTime?)now), cancellationToken);

        return Result.Success();
    }
}
