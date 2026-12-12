using BiteRush.BLL.Services;
using Food_Delivery_System___BITERUSH.Models;
using Microsoft.AspNetCore.Mvc;

namespace Food_Delivery_System___BITERUSH.Controllers
{
    // Admin: all customer orders
    public class OrdersController : AdminControllerBase
    {
        private const int PageSize = 10;

        private readonly IOrderService _orderService;

        public OrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        // /Admin/Orders?status=Pending&search=ahmed&page=1
        [HttpGet]
        public async Task<IActionResult> Index(string? status, string? search, int page = 1)
        {
            var orders = await _orderService.GetAllAsync(status, search);

            int totalPages = Math.Max(1, (int)Math.Ceiling(orders.Count / (double)PageSize));
            page = Math.Clamp(page, 1, totalPages);

            var counts = await _orderService.CountByStatusAsync();

            var model = new OrdersPageViewModel
            {
                Orders = orders.Skip((page - 1) * PageSize).Take(PageSize).ToList(),
                FilteredCount = orders.Count,
                CountByStatus = counts,
                AllCount = counts.Values.Sum(),
                Status = status,
                Search = search,
                Page = page,
                TotalPages = totalPages
            };

            return View(model);
        }

        // /Admin/Orders/Details/5  -> invoice + update status + payment + customer
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var order = await _orderService.GetAsync(id);
            if (order == null)
                return NotFound();

            return View(order);
        }

        // Used by the status list in the table and by the "Update status" card
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status, string? returnUrl)
        {
            string? error = await _orderService.UpdateStatusAsync(id, status);

            if (error != null)
                TempData["Error"] = error;
            else
                TempData["Success"] = "Order status updated.";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Details", new { id });
        }

        // The cash was collected -> Delivered + Paid
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkDelivered(int id)
        {
            string? error = await _orderService.MarkDeliveredAsync(id);

            if (error != null)
                TempData["Error"] = error;
            else
                TempData["Success"] = "Order marked as delivered & paid.";

            return RedirectToAction("Details", new { id });
        }
    }
}
