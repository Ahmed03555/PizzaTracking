using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PizzaTracking.Domain.Entities;

namespace PizzaTracking.Infrastructure.Persistence.Configurations;

public sealed class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        // Same pizza = one line per cart (also serves "items of cart X" lookups).
        builder.HasIndex(c => new { c.CartId, c.PizzaId }).IsUnique();

        builder.Property(c => c.Quantity).IsRequired();

        builder.HasOne(p => p.Pizza)
            .WithMany()
            .HasForeignKey(p => p.PizzaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(ci => !ci.Pizza.IsDeleted);
    }
}
