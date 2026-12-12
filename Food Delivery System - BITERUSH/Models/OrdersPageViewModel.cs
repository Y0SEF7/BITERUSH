using BiteRush.BLL.DTOs;

namespace Food_Delivery_System___BITERUSH.Models
{
    // Everything the admin Orders page needs
    public class OrdersPageViewModel
    {
        public List<OrderDto> Orders { get; set; } = new List<OrderDto>();   // the current page only
        public int FilteredCount { get; set; }
        public Dictionary<string, int> CountByStatus { get; set; } = new Dictionary<string, int>();
        public int AllCount { get; set; }

        public string? Status { get; set; }
        public string? Search { get; set; }
        public int Page { get; set; }
        public int TotalPages { get; set; }
    }
}
