using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PizzaTracking.Domain.Entities;

namespace PizzaTracking.Infrastructure.Persistence.Configurations;

public sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.Property(oi => oi.PizzaNameSnapshot).HasMaxLength(200).IsRequired();
        builder.Property(oi => oi.UnitPrice).HasColumnType("decimal(18,2)");
        builder.Property(oi => oi.Quantity).IsRequired();
        builder.Property(oi => oi.LineTotal).HasColumnType("decimal(18,2)");

        builder.HasOne(oi => oi.Pizza)
            .WithMany()
            .HasForeignKey(oi => oi.PizzaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
