using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Cart.Commands.RemoveCartItem;

public sealed record RemoveCartItemCommand(Guid ItemId) : ICommand;
