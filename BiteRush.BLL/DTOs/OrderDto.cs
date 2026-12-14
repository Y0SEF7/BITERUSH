namespace BiteRush.BLL.DTOs
{
    // One order with everything needed for: My Orders, order details, invoice, admin Orders
    public class OrderDto
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = string.Empty;    // "ORD-1024"
        public string InvoiceNumber { get; set; } = string.Empty;  // "INV-1024"
        public DateTime OrderDate { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public string Status { get; set; } = string.Empty;         // Pending, Preparing, OutForDelivery, Delivered, Cancelled
        public string PaymentStatus { get; set; } = string.Empty;  // Paid (Delivered) or Unpaid (any other status)
        public List<string> NextStatuses { get; set; } = new List<string>();   // the statuses the admin can choose in the status list (never Delivered)
        public bool CanMarkDelivered { get; set; }                         // "Mark delivered & paid" is allowed (Out for delivery)

        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;

        // Delivery details typed at checkout
        public string DeliveryName { get; set; } = string.Empty;
        public string DeliveryPhone { get; set; } = string.Empty;
        public string Street { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public string? BuildingDetails { get; set; }
        public string? Notes { get; set; }

        public List<OrderItemDto> Items { get; set; } = new List<OrderItemDto>();
        public int ItemsCount { get; set; }        // total quantity
        public decimal Subtotal { get; set; }
        public decimal DeliveryFee { get; set; }
        public decimal Total { get; set; }

        // Pending, Preparing, OutForDelivery = still on the way
        public bool IsActive => Status == "Pending" || Status == "Preparing" || Status == "OutForDelivery";
    }

    public class OrderItemDto
    {
        public int ProductId { get; set; }
        public string NameEn { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string? ImagePath { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }      // the price when the order was placed
        public decimal LineTotal { get; set; }
    }
}
