using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PizzaTracking.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Infrastructure.Data.Configrationes
{
    public class DeliveryConfigration : IEntityTypeConfiguration<Delivery>
    {
        public void Configure(EntityTypeBuilder<Delivery> builder)
        {
            builder.Property(d => d.Status)
                .HasConversion<string>()
                .IsRequired();

            builder.Property(d => d.AssignedAt)
                .IsRequired();

            builder.Property(d => d.RowVersion)
                .IsRowVersion();

            builder.Property(d=>d.LastLatitude)
                .HasColumnType("decimal(9,6)");

            builder.Property(d => d.LastLongitude)
                .HasColumnType("decimal(9,6)");


            builder.HasOne(d => d.Driver)
                .WithMany(di => di.Deliveries)
                .HasForeignKey(d => d.DriverId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(d => d.DriverId)
               .IsUnique()
               .HasFilter("[Status] IN ('Assigned', 'Accepted', 'InTransit')");
        }
    }
}
