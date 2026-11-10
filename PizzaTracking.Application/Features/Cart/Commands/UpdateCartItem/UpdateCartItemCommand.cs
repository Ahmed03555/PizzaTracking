using System.Text.Json.Serialization;
using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Cart.Commands.UpdateCartItem;

public sealed record UpdateCartItemCommand(int Quantity) : ICommand
{
    [JsonIgnore]
    public Guid ItemId { get; init; }
}
