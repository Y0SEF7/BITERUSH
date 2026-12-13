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
            // Every order has one invoice -> the same query as the Orders page (all statuses)
            var result = await _orderService.GetPageAsync(null, search, page, PageSize);
            var totals = await _orderService.GetPaymentTotalsAsync(search);

            var model = new InvoicesPageViewModel
            {
                Invoices = result.Items,
                FilteredCount = result.TotalCount,
                PaidTotal = totals.Paid,
                UnpaidTotal = totals.Unpaid,
                Search = search,
                Page = result.Page,
                TotalPages = result.TotalPages
            };

            return View(model);
        }
    }
}
