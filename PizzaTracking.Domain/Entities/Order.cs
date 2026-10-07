using PizzaTracking.Domain.enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Domain.Entities
{
    public class Order : BaseEntity
    {
        public string OrderNumber { get; set; } = default!;

        public Guid CustomerId { get; set; }
        public OrderStatus Status { get; set; } = OrderStatus.Pending;
        public decimal TotalAmount { get; set; }
        public string DeliveryAddress { get; set; } = default!;
        public double? DeliveryLatitude { get; set; }
        public double? DeliveryLongitude { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ConfirmedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public DateTime? PreoaringAt { get; set; }
        public DateTime? ReadyAt { get; set; }
        public DateTime? OutForDeliveryAt { get; set; }
        public DateTime? CancelledAt { get; set; }

        public string? CancelledReason { get; set; }

        public byte[] RowVersaion { get; set; } = default!; // For optimistic concurrency control
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
        public Delivery Delivery { get; set; } = default!;
    }
}
