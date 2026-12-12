using BiteRush.BLL.DTOs;

namespace Food_Delivery_System___BITERUSH.Models
{
    // Everything the admin Invoices page needs (an invoice = an order + its invoice number)
    public class InvoicesPageViewModel
    {
        public List<OrderDto> Invoices { get; set; } = new List<OrderDto>();
        public int FilteredCount { get; set; }
        public decimal PaidTotal { get; set; }
        public decimal UnpaidTotal { get; set; }

        public string? Search { get; set; }
        public int Page { get; set; }
        public int TotalPages { get; set; }
    }
}
