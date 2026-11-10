using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Categories.Commands.DeleteCategory;

/// <summary>Deletion is blocked while any pizza (even soft-deleted, FK is Restrict) uses the category.</summary>
internal sealed class DeleteCategoryCommandHandler(IApplicationDbContext db) : ICommandHandler<DeleteCategoryCommand>
{
    public async Task<Result> Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);
        if (category is null)
            return CategoryErrors.NotFound;

        if (await db.Pizzas.IgnoreQueryFilters().AnyAsync(p => p.CategoryId == request.Id, cancellationToken))
            return CategoryErrors.HasPizzas;

        db.Categories.Remove(category);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
