using System.Text.Json.Serialization;
using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Orders.Commands.CancelOrder;

/// <summary>Customer cancels their own order (only while Pending).</summary>
public sealed record CancelOrderCommand(string? Reason) : ICommand
{
    [JsonIgnore]
    public Guid OrderId { get; init; }
}
