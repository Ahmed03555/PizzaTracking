using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Auth.Commands.Logout;

/// <summary>Revokes the refresh token. The short-lived access token simply expires.</summary>
public sealed record LogoutCommand(string RefreshToken) : ICommand;
