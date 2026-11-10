using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Pizzas.Queries.GetPizzas;

namespace PizzaTracking.Application.Features.Pizzas.Queries.GetPizzaById;

public sealed record GetPizzaByIdQuery(Guid Id) : IQuery<PizzaDto>;
