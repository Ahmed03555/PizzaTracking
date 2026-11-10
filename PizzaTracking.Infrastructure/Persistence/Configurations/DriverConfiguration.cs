using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Infrastructure.Identity;

namespace PizzaTracking.Infrastructure.Persistence.Configurations;

public sealed class DriverConfiguration : IEntityTypeConfiguration<Driver>
{
    public void Configure(EntityTypeBuilder<Driver> builder)
    {
        // Keep the existing table name (the DbSet is called "Drivers").
        builder.ToTable("Driver");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(d => d.VehicleInfo).HasMaxLength(200);
        builder.Property(d => d.IsAvailable).IsRequired();
        builder.Property(d => d.IsActive).IsRequired();

        builder.HasIndex(d => d.UserId).IsUnique();
    }
}
