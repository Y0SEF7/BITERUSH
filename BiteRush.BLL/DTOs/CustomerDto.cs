namespace BiteRush.BLL.DTOs
{
    // One row in the admin Customers page
    public class CustomerDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int OrdersCount { get; set; }
        public int ActiveOrders { get; set; }
        public decimal TotalSpent { get; set; }     // delivered orders only
    }
}
