using PizzaTracking.Domain.Common;

namespace PizzaTracking.Domain.Errors;

public static class CategoryErrors
{
    public static readonly Error NameRequired = Error.Validation("Category.Name.Required", "Category name is required.");
    public static readonly Error NotFound = Error.NotFound("Category.NotFound", "Category not found.");
    public static readonly Error NameTaken = Error.Conflict("Category.NameTaken", "A category with this name already exists.");
    public static readonly Error HasPizzas = Error.Conflict("Category.HasPizzas", "Category still contains pizzas.");
}
