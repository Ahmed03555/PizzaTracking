using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Drivers.Commands.CreateDriver;

/// <summary>Admin creates a driver account (drivers can never self-register with a role).</summary>
public sealed record CreateDriverCommand(
    string Email,
    string Password,
    string FullName,
    string? PhoneNumber,
    string? VehicleInfo) : ICommand<Guid>;
