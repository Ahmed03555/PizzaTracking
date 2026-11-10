using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PizzaTracking.Domain.Entities;

namespace PizzaTracking.Infrastructure.Persistence.Configurations;

public sealed class PizzaConfiguration : IEntityTypeConfiguration<Pizza>
{
    public void Configure(EntityTypeBuilder<Pizza> builder)
    {
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name).IsRequired().HasMaxLength(100);
        builder.Property(p => p.Description).HasMaxLength(500);
        builder.Property(p => p.ImageUrl).HasMaxLength(200);
        builder.Property(p => p.RowVersion).IsRowVersion();
        builder.Property(p => p.Price).HasColumnType("decimal(18,2)");

        builder.HasOne(p => p.Category)
            .WithMany(c => c.Pizzas)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // ---- Indexes ----
        // Unique name + autocomplete "Name LIKE 'term%'" (index seek).
        builder.HasIndex(p => p.Name).IsUnique();

        // Menu filtered by category: WHERE CategoryId = @c AND IsAvailable = 1.
        builder.HasIndex(p => new { p.CategoryId, p.IsAvailable });

        // COVERING index for the menu page: WHERE IsDeleted = 0 AND IsAvailable = 1 ORDER BY Name.
        // INCLUDE columns → SQL Server answers the query from the index alone (no key lookups).
        builder.HasIndex(p => new { p.IsDeleted, p.IsAvailable, p.Name })
            .IncludeProperties(p => new { p.Price, p.ImageUrl, p.CategoryId });

        builder.HasQueryFilter(p => !p.IsDeleted);
    }
}
