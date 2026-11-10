using System.Text.Json.Serialization;
using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Orders.Commands.AssignDriver;

/// <summary>Admin assigns an available driver to a Ready order (creates a Delivery).</summary>
public sealed record AssignDriverCommand(Guid DriverId) : ICommand
{
    [JsonIgnore]
    public Guid OrderId { get; init; }
}
