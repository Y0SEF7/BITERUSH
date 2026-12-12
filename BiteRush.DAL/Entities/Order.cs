using BiteRush.DAL.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BiteRush.DAL.Entities
{
    public class Order
    {
        public int OrderId { get; set; }
        public int CustomerId { get; set; }
        public DateTime OrderDate { get; set; }
        public OrderStatus Status { get; set; }
        public string DeliveryName { get; set; } = string.Empty;
        public string DeliveryPhone { get; set; } = string.Empty;
        public string Street { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public string? BuildingDetails { get; set; }
        public string? Notes { get; set; }
        public decimal DeliveryFee { get; set; }
        public DateTime? DeliveredAt { get; set; }

        // Navigation Properties
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
        public Customer Customer { get; set; } = null!;
        public Invoice? Invoice { get; set; }   // created with the order, but optional when loading
    }
}
