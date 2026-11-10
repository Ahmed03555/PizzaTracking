namespace PizzaTracking.Application.Common.Interfaces;

/// <summary>
/// The authenticated caller. Identity ALWAYS comes from the JWT, never from the request body
/// (prevents a driver/customer from spoofing someone else's id).
/// </summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
    Guid? DriverId { get; }
    bool IsAuthenticated { get; }
    bool IsInRole(string role);

    /// <summary>Use only behind [Authorize] endpoints.</summary>
    Guid RequiredUserId => UserId ?? throw new UnauthorizedAccessException("User is not authenticated.");
}
