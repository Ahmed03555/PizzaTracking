using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Auth.Common;

namespace PizzaTracking.Application.Features.Auth.Commands.RefreshToken;

/// <summary>Exchange a refresh token for a new pair (rotation).</summary>
public sealed record RefreshTokenCommand(string RefreshToken) : ICommand<AuthResponse>
{
    public string? IpAddress { get; init; }
}
