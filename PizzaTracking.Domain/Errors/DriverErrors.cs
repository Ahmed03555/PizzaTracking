using PizzaTracking.Domain.Common;

namespace PizzaTracking.Domain.Errors;

public static class DriverErrors
{
    public static readonly Error NotFound = Error.NotFound("Driver.NotFound", "Driver not found.");
    public static readonly Error NotAvailable = Error.Conflict("Driver.NotAvailable", "Driver is not available or already has an active delivery.");
    public static readonly Error ProfileMissing = Error.Forbidden("Driver.ProfileMissing", "Current user has no driver profile.");
}
