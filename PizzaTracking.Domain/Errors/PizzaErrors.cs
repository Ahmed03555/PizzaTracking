using PizzaTracking.Domain.Common;

namespace PizzaTracking.Domain.Errors;

public static class PizzaErrors
{
    public static readonly Error NameRequired = Error.Validation("Pizza.Name.Required", "Pizza name is required.");
    public static readonly Error NotFound = Error.NotFound("Pizza.NotFound", "Pizza not found.");
    public static readonly Error PriceInvalid = Error.Validation("Pizza.Price.Invalid", "Pizza price is invalid.");
    public static readonly Error NotAvailable = Error.Conflict("Pizza.NotAvailable", "Pizza is not available.");
    public static readonly Error ConcurrencyConflict = Error.Conflict("Pizza.Concurrency", "The pizza was modified by someone else. Refresh and try again.");
        public static readonly Error NameTaken = Error.Conflict("Pizza.NameTaken", "A pizza with this name already exists.");
    public static readonly Error InvalidImage = Error.Validation("Pizza.InvalidImage", "Image must be a JPEG, PNG or WebP file up to 5 MB.");
}
