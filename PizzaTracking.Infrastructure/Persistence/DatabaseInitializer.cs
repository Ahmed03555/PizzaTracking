using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Infrastructure.Identity;

namespace PizzaTracking.Infrastructure.Persistence;

/// <summary>
/// Applies migrations and seeds roles, the first admin and a demo menu.
/// Safe with several API instances: EF Core 9 takes a database lock while migrating,
/// and seeding conflicts (another instance was faster) are only logged.
/// </summary>
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        var config = provider.GetRequiredService<IConfiguration>();
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));
        var db = provider.GetRequiredService<AppDbContext>();

        if (config.GetValue("Database:MigrateOnStartup", false))
        {
            logger.LogInformation("Applying database migrations...");
            await db.Database.MigrateAsync(ct);
        }

        if (!config.GetValue("Database:SeedOnStartup", false))
            return;

        try
        {
            await SeedRolesAsync(provider.GetRequiredService<RoleManager<IdentityRole<Guid>>>());
            await SeedAdminAsync(provider.GetRequiredService<UserManager<ApplicationUser>>(), config, logger);
            await SeedMenuAsync(db, ct);
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException)
        {
            logger.LogWarning(ex, "Seeding skipped (probably done by another instance)");
        }
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole<Guid>> roles)
    {
        foreach (var role in Roles.All)
        {
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole<Guid>(role));
        }
    }

    private static async Task SeedAdminAsync(UserManager<ApplicationUser> users, IConfiguration config, ILogger logger)
    {
        var email = config["Seed:AdminEmail"];
        var password = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return; // never hard-code credentials

        if (await users.FindByEmailAsync(email) is not null)
            return;

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = "Admin",
            CreatedAt = DateTime.UtcNow
        };

        var result = await users.CreateAsync(admin, password);
        if (result.Succeeded)
            await users.AddToRoleAsync(admin, Roles.Admin);
        else
            logger.LogWarning("Admin seed failed: {Errors}", string.Join(", ", result.Errors.Select(e => e.Description)));
    }

    private static async Task SeedMenuAsync(AppDbContext db, CancellationToken ct)
    {
        if (await db.Categories.AnyAsync(ct))
            return;

        var classic = new Category { Name = "Classic", Description = "Timeless favourites" };
        var spicy = new Category { Name = "Spicy", Description = "For the brave" };
        var veggie = new Category { Name = "Vegetarian", Description = "No meat, all flavour" };

        db.Categories.AddRange(classic, spicy, veggie);
        db.Pizzas.AddRange(
            new Pizza { Category = classic, Name = "Margherita", Description = "Tomato, mozzarella, basil", Price = 8.00m },
            new Pizza { Category = classic, Name = "Pepperoni", Description = "Pepperoni, mozzarella", Price = 9.50m },
            new Pizza { Category = classic, Name = "Four Cheese", Description = "Mozzarella, gorgonzola, parmesan, fontina", Price = 10.50m },
            new Pizza { Category = spicy, Name = "Diavola", Description = "Spicy salami, chili", Price = 10.00m },
            new Pizza { Category = spicy, Name = "Hot Chicken", Description = "Chicken, jalapeños, sriracha", Price = 11.00m },
            new Pizza { Category = veggie, Name = "Veggie Supreme", Description = "Peppers, olives, mushrooms, onion", Price = 9.00m },
            new Pizza { Category = veggie, Name = "Mushroom Truffle", Description = "Mushrooms, truffle oil", Price = 11.50m });

        await db.SaveChangesAsync(ct);
    }
}
