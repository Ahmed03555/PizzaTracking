using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Categories.Commands.CreateCategory;

internal sealed class CreateCategoryCommandHandler(IApplicationDbContext db)
    : ICommandHandler<CreateCategoryCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();

        // AnyAsync → "SELECT 1 ... WHERE Name = @p" on the unique index (cheap).
        if (await db.Categories.AnyAsync(c => c.Name == name, cancellationToken))
            return CategoryErrors.NameTaken;

        var category = new Category { Name = name, Description = request.Description?.Trim() };
        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);

        return category.Id;
    }
}
