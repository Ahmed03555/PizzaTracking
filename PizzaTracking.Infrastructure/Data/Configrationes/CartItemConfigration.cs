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
    public class CartItemConfigration : IEntityTypeConfiguration<CartItem>
    {
        public void Configure(EntityTypeBuilder<CartItem> builder)
        {
            builder.HasIndex(c => new { c.CartId, c.PizzaId })
                .IsUnique();

            builder.Property(c => c.Quantity)
                .IsRequired();
            builder.HasOne(p => p.Pizza)
                .WithMany()
                .HasForeignKey(p => p.PizzaId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasQueryFilter(ci => !ci.Pizza.IsDeleted);
        }
    }
}
