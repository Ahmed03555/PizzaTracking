using Microsoft.EntityFrameworkCore;
using PizzaTracking.Domain.Entities;

namespace PizzaTracking.Application.Common.Interfaces;

/// <summary>
/// Port to the database. EF Core DbContext already is a Repository + Unit of Work,
/// so we expose DbSets directly instead of a generic repository (docs §28).
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Category> Categories { get; }
    DbSet<Pizza> Pizzas { get; }
    DbSet<Cart> Carts { get; }
    DbSet<CartItem> CartItems { get; }
    DbSet<Order> Orders { get; }
    DbSet<OrderItem> OrderItems { get; }
    DbSet<Driver> Drivers { get; }
    DbSet<Delivery> Deliveries { get; }
    DbSet<RefreshToken> RefreshTokens { get; }

    /// <summary>One SaveChanges = one transaction (EF wraps it automatically).</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
