using System.ComponentModel.DataAnnotations;

namespace PizzaTracking.Infrastructure.Identity;

/// <summary>Strongly-typed "Jwt" section (Options pattern). Key comes from env vars / secrets, never git.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required] public string Issuer { get; init; } = "PizzaTracking";
    [Required] public string Audience { get; init; } = "PizzaTracking.Clients";

    /// <summary>At least 32 characters (256-bit HMAC key).</summary>
    [Required, MinLength(32)] public string Key { get; init; } = string.Empty;

    [Range(1, 60)] public int AccessTokenMinutes { get; init; } = 15;
    [Range(1, 60)] public int RefreshTokenDays { get; init; } = 14;
}
