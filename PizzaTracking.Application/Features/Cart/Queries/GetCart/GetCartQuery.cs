using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Cart.Queries.GetCart;

/// <summary>Current customer's cart with a server-calculated total.</summary>
public sealed record GetCartQuery : IQuery<CartDto>;
