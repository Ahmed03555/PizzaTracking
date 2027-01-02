using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Pizzas.Commands.UpdatePizza;

internal sealed class UpdatePizzaCommandHandler(IApplicationDbContext db) : ICommandHandler<UpdatePizzaCommand>
{
    public async Task<Result> Handle(UpdatePizzaCommand request, CancellationToken cancellationToken)
    {
        var pizza = await db.Pizzas.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);
        if (pizza is null)
            return PizzaErrors.NotFound;

        var name = request.Name.Trim();
        if (await db.Pizzas.IgnoreQueryFilters().AnyAsync(p => p.Name == name && p.Id != request.Id, cancellationToken))
            return PizzaErrors.NameTaken;

        if (pizza.CategoryId != request.CategoryId &&
            !await db.Categories.AnyAsync(c => c.Id == request.CategoryId && c.IsActive, cancellationToken))
            return CategoryErrors.NotFound;

        pizza.CategoryId = request.CategoryId;
        pizza.Name = name;
        pizza.Description = request.Description?.Trim();
        pizza.Price = request.Price; // existing orders keep their snapshot price
        pizza.IsAvailable = request.IsAvailable;

        return await db.SaveChangesWithConcurrencyAsync(PizzaErrors.ConcurrencyConflict, cancellationToken);
    }
}
