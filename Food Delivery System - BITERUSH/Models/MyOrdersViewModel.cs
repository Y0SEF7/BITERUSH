using BiteRush.BLL.DTOs;

namespace Food_Delivery_System___BITERUSH.Models
{
    // Everything the customer "My Orders" page needs
    public class MyOrdersViewModel
    {
        public List<OrderDto> Orders { get; set; } = new List<OrderDto>();   // after the filter
        public OrderDto? ActiveOrder { get; set; }                           // the blue card at the top
        public string Filter { get; set; } = "all";                          // all / active / completed / cancelled

        public int AllCount { get; set; }
        public int ActiveCount { get; set; }
        public int CompletedCount { get; set; }
        public int CancelledCount { get; set; }
    }
}
