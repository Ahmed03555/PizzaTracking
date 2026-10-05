using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Domain.Entities
{
    public class Driver : BaseEntity
    {
        public Guid UserId { get; set; }
        public string? VehicleInfo { get; set; }
        public bool IsAvailable { get; set; } = true;
        public bool IsActive { get; set; } = true;

        public ICollection<Delivery> Deliveries { get; set; } = new List<Delivery>();
    }
}
