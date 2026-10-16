using PizzaTracking.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application.Common.Model.Cart.Comman
{
    public sealed record CartItemsDto(Guid Id, Guid PizzaId, int Quantity, string? ImageUrl,
        decimal UnitePrice, decimal LineToTal /* the total price = pizza.price * quantity*/);
    
    public sealed record CartDto(Guid Id, IReadOnlyList<CartItemsDto> Items)
    {
        public int TotalItems = Items.Sum(i => i.Quantity);
        public decimal TotalAmount = Items.Sum(i => i.LineToTal);
    }
}
