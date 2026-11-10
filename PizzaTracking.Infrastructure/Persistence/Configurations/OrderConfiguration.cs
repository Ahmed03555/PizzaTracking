using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Infrastructure.Identity;

namespace PizzaTracking.Infrastructure.Persistence.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.Property(o => o.OrderNumber).HasMaxLength(100).IsRequired();

        // ---- Indexes (each one matches a real query) ----
        // Lookup / search by order number (admin search uses StartsWith → index seek).
        builder.HasIndex(o => o.OrderNumber).IsUnique();
        // "My orders" + "my active order": WHERE CustomerId = @id ORDER BY CreatedAt DESC.
        builder.HasIndex(o => new { o.CustomerId, o.CreatedAt });
        // Admin board + dashboard: WHERE Status IN (...) / CreatedAt >= today ORDER BY CreatedAt.
        builder.HasIndex(o => new { o.Status, o.CreatedAt });

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(o => o.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(o => o.Status).HasConversion<string>();
        builder.Property(o => o.TotalAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(o => o.DeliveryAddress).HasMaxLength(500).IsRequired();

        // double → float. decimal(18,2) only kept 2 decimals (~1 km precision!) - fixed.
        builder.Property(o => o.DeliveryLatitude);
        builder.Property(o => o.DeliveryLongitude);

        builder.Property(o => o.Notes).HasMaxLength(1000);
        builder.Property(o => o.CreatedAt).IsRequired();
        builder.Property(o => o.CancelledReason).HasMaxLength(500);

        // Optimistic concurrency (two admins / admin + customer at the same time → 409).
        builder.Property(o => o.RowVersion).IsRowVersion();

        builder.HasMany(o => o.OrderItems)
            .WithOne(oi => oi.Order)
            .HasForeignKey(oi => oi.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // Unique OrderId on Delivery → an order can never get two drivers.
        builder.HasOne(o => o.Delivery)
            .WithOne(d => d.Order)
            .HasForeignKey<Delivery>(d => d.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(o => o.IsActive);
    }
}
