namespace PizzaTracking.WebAPI.Authorization;

/// <summary>Policy names used by [Authorize(Policy = ...)] (docs §12.8).</summary>
public static class Policies
{
    public const string AdminOnly = nameof(AdminOnly);
    public const string CustomerOnly = nameof(CustomerOnly);
    public const string DriverOnly = nameof(DriverOnly);
}

/// <summary>Rate limiter policy names.</summary>
public static class RateLimitPolicies
{
    public const string Auth = "auth";
    public const string DriverLocation = "driver-location";
    public const string Search = "search";
}
