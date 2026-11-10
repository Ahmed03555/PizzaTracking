using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Pizzas.Commands.DeletePizza;

internal sealed class DeletePizzaCommandHandler(IApplicationDbContext db) : ICommandHandler<DeletePizzaCommand>
{
    public async Task<Result> Handle(DeletePizzaCommand request, CancellationToken cancellationToken)
    {
        var pizza = await db.Pizzas.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);
        if (pizza is null)
            return PizzaErrors.NotFound;

        pizza.IsDeleted = true;
        pizza.IsAvailable = false;
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
