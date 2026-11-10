using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Errors;
using PizzaTracking.Infrastructure.Persistence;

namespace PizzaTracking.Infrastructure.Identity;

/// <summary>Adapter over ASP.NET Core Identity (password hashing, lockout, roles).</summary>
internal sealed class IdentityService(
    UserManager<ApplicationUser> users,
    AppDbContext db,
    TimeProvider clock) : IIdentityService
{
    public async Task<Result<Guid>> RegisterAsync(
        string email, string password, string fullName, string? phone, string role, CancellationToken ct = default)
    {
        email = email.Trim();
        if (await users.FindByEmailAsync(email) is not null)
            return AuthErrors.EmailTaken;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = fullName.Trim(),
            PhoneNumber = phone?.Trim(),
            CreatedAt = clock.GetUtcNow().UtcDateTime,
            IsActive = true
        };

        var created = await users.CreateAsync(user, password);
        if (!created.Succeeded)
            return AuthErrors.RegistrationFailed(string.Join(" ", created.Errors.Select(e => e.Description)));

        await users.AddToRoleAsync(user, role);
        return user.Id;
    }

    public async Task<Result<UserIdentity>> ValidateCredentialsAsync(string email, string password, CancellationToken ct = default)
    {
        var user = await users.FindByEmailAsync(email.Trim());
        if (user is null || !user.IsActive)
            return AuthErrors.InvalidCredentials;

        if (await users.IsLockedOutAsync(user))
            return AuthErrors.LockedOut;

        if (!await users.CheckPasswordAsync(user, password))
        {
            await users.AccessFailedAsync(user); // brute-force protection → lockout
            return AuthErrors.InvalidCredentials;
        }

        if (user.AccessFailedCount > 0)
            await users.ResetAccessFailedCountAsync(user);

        var roles = await users.GetRolesAsync(user);
        return new UserIdentity(user.Id, user.Email!, user.FirstName, roles.ToList());
    }

    public async Task<UserIdentity?> FindByIdAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || !user.IsActive)
            return null;

        var roles = await users.GetRolesAsync(user);
        return new UserIdentity(user.Id, user.Email!, user.FirstName, roles.ToList());
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetDisplayNamesAsync(
        IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        if (userIds.Count == 0)
            return new Dictionary<Guid, string>();

        // ONE query: WHERE Id IN (...) selecting only 2 columns.
        return await db.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FirstName })
            .ToDictionaryAsync(u => u.Id, u => u.FirstName, ct);
    }
}
