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
    public class DriverConfigration : IEntityTypeConfiguration<Driver>
    {
        public void Configure(EntityTypeBuilder<Driver> builder)
        {
            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(d => d.VehicleInfo)
                .HasMaxLength(200);

            builder.Property(d => d.IsAvailable)
                .IsRequired();
            builder.HasIndex(d => d.UserId)
                .IsUnique();

            builder.Property(d => d.IsActive)
                .IsRequired();

        }
    }
}
