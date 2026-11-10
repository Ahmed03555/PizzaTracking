using System.Text.Json.Serialization;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Auth.Common;

namespace PizzaTracking.Application.Features.Auth.Commands.Register;

/// <summary>Public registration ALWAYS creates a Customer (no role parameter on purpose).</summary>
public sealed record RegisterCommand(string Email, string Password, string FullName, string? PhoneNumber)
    : ICommand<AuthResponse>
{
    /// <summary>Set by the API from the connection, never from the JSON body.</summary>
    [JsonIgnore]
    public string? IpAddress { get; init; }
}
