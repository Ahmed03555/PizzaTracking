using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Auth.Common;

namespace PizzaTracking.Application.Features.Auth.Commands.Login;

public sealed record LoginCommand(string Email, string Password) : ICommand<AuthResponse>
{
    public string? IpAddress { get; init; }
}
