using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Domain.Entities
{
    public class Pizza : BaseEntity
    {
        public Guid CategoryId { get; set; }
        public string Name { get; set; } = default!;

        public string? Description { get; set; }
        public decimal Price { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsAvailable { get; set; } = true;
        public bool IsDeleted { get; set; } 
        public byte[] RowVersion { get; set; } = default!; // For optimistic concurrency control
        public Category Category { get; set; } = default!;
    }
}
