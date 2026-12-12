using BiteRush.BLL.Services;
using Food_Delivery_System___BITERUSH.Models;
using Microsoft.AspNetCore.Mvc;

namespace Food_Delivery_System___BITERUSH.Controllers
{
    // Admin: every invoice (one invoice for each order)
    public class InvoicesController : AdminControllerBase
    {
        private const int PageSize = 10;

        private readonly IOrderService _orderService;

        public InvoicesController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        // /Admin/Invoices?search=INV-1024&page=1
        [HttpGet]
        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            var orders = await _orderService.GetAllAsync(null, search);

            int totalPages = Math.Max(1, (int)Math.Ceiling(orders.Count / (double)PageSize));
            page = Math.Clamp(page, 1, totalPages);

            var model = new InvoicesPageViewModel
            {
                Invoices = orders.Skip((page - 1) * PageSize).Take(PageSize).ToList(),
                FilteredCount = orders.Count,
                PaidTotal = orders.Where(o => o.PaymentStatus == "Paid").Sum(o => o.Total),
                UnpaidTotal = orders.Where(o => o.PaymentStatus == "Unpaid").Sum(o => o.Total),
                Search = search,
                Page = page,
                TotalPages = totalPages
            };

            return View(model);
        }
    }
}
