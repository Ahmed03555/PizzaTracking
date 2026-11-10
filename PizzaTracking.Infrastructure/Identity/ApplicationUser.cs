using Microsoft.AspNetCore.Identity;

namespace PizzaTracking.Infrastructure.Identity;

/// <summary>ASP.NET Core Identity user (table AspNetUsers).</summary>
public class ApplicationUser : IdentityUser<Guid>
{
    /// <summary>Display name shown to drivers/admins (holds the full name).</summary>
    public string FirstName { get; set; } = default!;

    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; } = true;
}
