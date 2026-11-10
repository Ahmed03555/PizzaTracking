namespace PizzaTracking.Application.Common.Constants;

public static class Roles
{
    public const string Customer = "Customer";
    public const string Admin = "Admin";
    public const string Driver = "Driver";

    public static readonly string[] All = { Customer, Admin, Driver };
}
