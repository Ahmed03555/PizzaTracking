using PizzaTracking.Domain.enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Domain.Entities
{
    public class Delivery : BaseEntity
    {
        public Guid OrderId { get; set; }
        public Guid DriverId { get; set; }
        public DeliveryStatus Status { get; set; } = DeliveryStatus.Assigned;
        public DateTime AssignedAt { get; set; }
        public DateTime? AcceptedAt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public double? LastLatitude { get; set; }
        public double? LastLongitude { get; set; }
        public DateTime? LastLocationAt { get; set; }

        public byte[] RowVersion { get; set; } = default!; // // Used for optimistic concurrency control to detect conflicting updates.
        

        public Order Order { get; set; } = default!;
        public Driver Driver { get; set; } = default!;
    }
}
