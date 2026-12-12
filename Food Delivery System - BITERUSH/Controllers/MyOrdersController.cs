using System.Security.Claims;
using BiteRush.BLL;
using BiteRush.BLL.Services;
using Food_Delivery_System___BITERUSH.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Food_Delivery_System___BITERUSH.Controllers
{
    // "My Orders" + one order with its invoice (customers only)
    [Authorize(Roles = Roles.Customer)]
    public class MyOrdersController : Controller
    {
        private readonly IOrderService _orderService;

        public MyOrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        private int CustomerId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // /MyOrders?filter=active   (all / active / completed / cancelled)
        [HttpGet]
        public async Task<IActionResult> Index(string? filter)
        {
            var orders = await _orderService.GetCustomerOrdersAsync(CustomerId);

            var model = new MyOrdersViewModel
            {
                Filter = filter ?? "all",
                AllCount = orders.Count,
                ActiveCount = orders.Count(o => o.IsActive),
                CompletedCount = orders.Count(o => o.Status == "Delivered"),
                CancelledCount = orders.Count(o => o.Status == "Cancelled"),
                ActiveOrder = orders.FirstOrDefault(o => o.IsActive),      // the newest order still on the way
                Orders = filter switch
                {
                    "active" => orders.Where(o => o.IsActive).ToList(),
                    "completed" => orders.Where(o => o.Status == "Delivered").ToList(),
                    "cancelled" => orders.Where(o => o.Status == "Cancelled").ToList(),
                    _ => orders
                }
            };

            return View(model);
        }

        // /MyOrders/Details/5  -> order tracker + invoice (also shown right after "Place order")
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var order = await _orderService.GetCustomerOrderAsync(CustomerId, id);
            if (order == null)
                return NotFound();

            return View(order);
        }
    }
}
