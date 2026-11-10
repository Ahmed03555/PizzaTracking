using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PizzaTracking.Domain.Entities;

namespace PizzaTracking.Infrastructure.Persistence.Configurations;

public sealed class DeliveryConfiguration : IEntityTypeConfiguration<Delivery>
{
    public void Configure(EntityTypeBuilder<Delivery> builder)
    {
        builder.Property(d => d.Status).HasConversion<string>().IsRequired();
        builder.Property(d => d.AssignedAt).IsRequired();
        builder.Property(d => d.RowVersion).IsRowVersion();

        // GPS coordinates are double in the domain → SQL "float" (no lossy decimal conversion).
        builder.Property(d => d.LastLatitude);
        builder.Property(d => d.LastLongitude);

        builder.HasOne(d => d.Driver)
            .WithMany(di => di.Deliveries)
            .HasForeignKey(d => d.DriverId)
            .OnDelete(DeleteBehavior.Restrict);

        // DB-level guarantee: a driver has at most ONE active delivery (docs §32).
        builder.HasIndex(d => d.DriverId)
            .IsUnique()
            .HasFilter("[Status] IN ('Assigned', 'Accepted', 'InTransit')");
    }
}
