using BiteRush.BLL.DTOs;

namespace Food_Delivery_System___BITERUSH.Models
{
    // Everything the admin Customers page needs
    public class CustomersPageViewModel
    {
        public List<CustomerDto> Customers { get; set; } = new List<CustomerDto>();
        public int FilteredCount { get; set; }

        public string? Search { get; set; }
        public int Page { get; set; }
        public int TotalPages { get; set; }
    }
}
