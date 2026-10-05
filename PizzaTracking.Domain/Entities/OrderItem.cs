using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Domain.Entities
{
    public class OrderItem : BaseEntity
    {
            public Guid OrderId { get; set; }
    public Guid PizzaId { get; set; }
    public string PizzaNameSnapshot { get; set; } = default!;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }

    public Order Order { get; set; } = default!;
    public Pizza Pizza { get; set; } = default!;
    }
}
