using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Domain.Entities
{
    public class CartItem : BaseEntity
    {
        public Guid CartId { get; set; }
        public Guid PizzaId { get; set; }
        public int Quantity { get; set; }

        public Cart Cart { get; set; } = default!;
        public Pizza Pizza { get; set; } = default!;
    }
}
