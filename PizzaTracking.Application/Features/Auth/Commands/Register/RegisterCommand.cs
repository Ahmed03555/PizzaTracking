using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Auth.Common;

namespace PizzaTracking.Application.Features.Auth.Commands.Register;

/// <summary>Public registration ALWAYS creates a Customer (no role parameter on purpose).</summary>
public sealed record RegisterCommand(string Email, string Password, string FullName, string? PhoneNumber)
    : ICommand<AuthResponse>
{
    public string? IpAddress { get; init; }
}
