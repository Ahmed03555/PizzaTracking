using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Pizzas.Commands.CreatePizza;

internal sealed class CreatePizzaCommandHandler(IApplicationDbContext db) : ICommandHandler<CreatePizzaCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreatePizzaCommand request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();

        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId && c.IsActive, cancellationToken))
            return CategoryErrors.NotFound;

        if (await db.Pizzas.IgnoreQueryFilters().AnyAsync(p => p.Name == name, cancellationToken))
            return PizzaErrors.NameTaken;

        var pizza = new Pizza
        {
            CategoryId = request.CategoryId,
            Name = name,
            Description = request.Description?.Trim(),
            Price = request.Price,
            IsAvailable = request.IsAvailable
        };

        db.Pizzas.Add(pizza);
        await db.SaveChangesAsync(cancellationToken);
        return pizza.Id;
    }
}
