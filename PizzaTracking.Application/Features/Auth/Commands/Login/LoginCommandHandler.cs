using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Auth.Common;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Features.Auth.Commands.Login;

internal sealed class LoginCommandHandler(
    IIdentityService identity,
    IApplicationDbContext db,
    ITokenService tokens,
    TimeProvider clock) : ICommandHandler<LoginCommand, AuthResponse>
{
    public async Task<Result<AuthResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await identity.ValidateCredentialsAsync(request.Email, request.Password, cancellationToken);
        if (user.IsFailure)
            return user.Error;

        return await AuthSessionIssuer.IssueAsync(
            db, tokens, user.Value, clock.GetUtcNow().UtcDateTime, request.IpAddress, cancellationToken);
    }
}
