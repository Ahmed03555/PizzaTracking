using System.Text.Json.Serialization;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Enums;

namespace PizzaTracking.Application.Features.Orders.Commands.UpdateOrderStatus;

/// <summary>Admin moves an order: Confirmed / Preparing / Ready / Cancelled (reject).</summary>
public sealed record UpdateOrderStatusCommand(OrderStatus Status, string? Reason) : ICommand
{
    [JsonIgnore]
    public Guid OrderId { get; init; }
}
