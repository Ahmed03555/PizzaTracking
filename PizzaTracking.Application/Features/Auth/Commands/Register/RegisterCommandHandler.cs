using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Auth.Common;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Features.Auth.Commands.Register;

internal sealed class RegisterCommandHandler(
    IIdentityService identity,
    IApplicationDbContext db,
    ITokenService tokens,
    TimeProvider clock) : ICommandHandler<RegisterCommand, AuthResponse>
{
    public async Task<Result<AuthResponse>> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var created = await identity.RegisterAsync(
            request.Email, request.Password, request.FullName, request.PhoneNumber, Roles.Customer, cancellationToken);
        if (created.IsFailure)
            return Result<AuthResponse>.Failure(created.Errors);

        var user = new UserIdentity(created.Value, request.Email.Trim(), request.FullName.Trim(), new[] { Roles.Customer });

        return await AuthSessionIssuer.IssueAsync(
            db, tokens, user, clock.GetUtcNow().UtcDateTime, request.IpAddress, cancellationToken);
    }
}
