using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Infrastructure.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Infrastructure.Data.Configrationes
{
    public class OrderConfigration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.Property(o => o.OrderNumber)
                .HasMaxLength(100)
                .IsRequired();

            builder.HasIndex(o => o.OrderNumber)
                .IsUnique(); // For good performance, we can add an index on OrderNumber since it is unique and will be used for lookups.
            
            builder.HasIndex(o => new { o.CustomerId, o.CreatedAt }); // For good performance, we can add an index on CustomerId and Status since it will be used for lookups.})

            builder.HasIndex(o => new { o.Status, o.CreatedAt }); // For good performance, we can add an index on CustomerId and Status since it will be used for lookups.
            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(o => o.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(o => o.Status)
                .HasConversion<string>();

            builder.Property(o => o.TotalAmount)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            builder.Property(o => o.DeliveryAddress)
                .HasMaxLength(500)
                .IsRequired();
            builder.Property(o => o.DeliveryLatitude)
                .HasColumnType("decimal(18,2)");

            builder.Property(o => o.DeliveryLongitude)
    .HasColumnType("decimal(18,2)");

            builder.Property(o => o.Notes)
                .HasMaxLength(1000);

            builder.Property(o => o.CreatedAt)
                .IsRequired();

            builder.Property(o => o.CancelledReason)
                .HasMaxLength(500);

            builder.Property(o => o.RowVersaion)
                .IsRowVersion();

            builder.HasMany(o => o.OrderItems)
                .WithOne(oi => oi.Order)
                .HasForeignKey(oi => oi.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(o => o.Delivery)
                .WithOne(d => d.Order)
                .HasForeignKey<Delivery>(d => d.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
