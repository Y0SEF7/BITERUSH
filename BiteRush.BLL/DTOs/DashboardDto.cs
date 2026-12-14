namespace BiteRush.BLL.DTOs
{
    // Everything the admin Dashboard shows
    public class DashboardDto
    {
        public int OrdersToday { get; set; }
        public int OrdersYesterday { get; set; }
        public decimal CashThisWeek { get; set; }          // orders delivered (DeliveredAt) in the last 7 days
        public int PendingOrders { get; set; }
        public int Customers { get; set; }
        public int NewCustomersThisWeek { get; set; }

        public int OrdersThisWeek { get; set; }
        public List<DayOrdersDto> Week { get; set; } = new List<DayOrdersDto>();     // last 7 days, oldest first
        public List<TopSellerDto> TopSellers { get; set; } = new List<TopSellerDto>();
        public List<RecentOrderDto> RecentOrders { get; set; } = new List<RecentOrderDto>();
    }

    public class DayOrdersDto
    {
        public string Day { get; set; } = string.Empty;    // "Sat", "Sun", ...
        public int Count { get; set; }
    }

    public class TopSellerDto
    {
        public string Name { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string? ImagePath { get; set; }
        public int Sold { get; set; }
    }

    public class RecentOrderDto
    {
        public int Id { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public int Items { get; set; }
        public decimal Total { get; set; }
        public string Status { get; set; } = string.Empty;  // Pending, Preparing, OutForDelivery, Delivered, Cancelled
        public DateTime OrderDate { get; set; }
    }
}
