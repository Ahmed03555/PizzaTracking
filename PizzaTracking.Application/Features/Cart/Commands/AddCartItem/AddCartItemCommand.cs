using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Cart.Commands.AddCartItem;

/// <summary>Adds a pizza (or increases the quantity if it is already in the cart).</summary>
public sealed record AddCartItemCommand(Guid PizzaId, int Quantity) : ICommand<Guid>;
