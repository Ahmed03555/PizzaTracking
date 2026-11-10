using System.Security.Claims;
using PizzaTracking.Application.Common.Interfaces;

namespace PizzaTracking.WebAPI.Services;

/// <summary>
/// Reads the caller from the JWT. Works for HTTP requests (HttpContext) and for SignalR
/// hub invocations (the hub calls <see cref="Use"/> with Context.User, because
/// IHttpContextAccessor is not reliable inside hubs).
/// </summary>
public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public const string SubjectClaim = "sub";
    public const string DriverIdClaim = "driver_id";

    private ClaimsPrincipal? _principal;

    private ClaimsPrincipal? Principal => _principal ?? accessor.HttpContext?.User;

    public Guid? UserId => ReadGuid(SubjectClaim);
    public Guid? DriverId => ReadGuid(DriverIdClaim);
    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public bool IsInRole(string role) => Principal?.IsInRole(role) == true;

    /// <summary>Explicitly set the principal (SignalR hubs).</summary>
    public void Use(ClaimsPrincipal principal) => _principal = principal;

    private Guid? ReadGuid(string claimType) =>
        Guid.TryParse(Principal?.FindFirstValue(claimType), out var id) ? id : null;
}
