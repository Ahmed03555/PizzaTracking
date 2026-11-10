using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Common.Interfaces;

public sealed record UserIdentity(Guid Id, string Email, string DisplayName, IReadOnlyList<string> Roles);

/// <summary>Wraps ASP.NET Core Identity so Application does not depend on it.</summary>
public interface IIdentityService
{
    Task<Result<Guid>> RegisterAsync(string email, string password, string fullName, string? phone, string role, CancellationToken ct = default);

    Task<Result<UserIdentity>> ValidateCredentialsAsync(string email, string password, CancellationToken ct = default);

    Task<UserIdentity?> FindByIdAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Batch lookup of display names - ONE query for many ids (avoids the N+1 problem
    /// of calling FindById inside a loop).
    /// </summary>
    Task<IReadOnlyDictionary<Guid, string>> GetDisplayNamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);
}
