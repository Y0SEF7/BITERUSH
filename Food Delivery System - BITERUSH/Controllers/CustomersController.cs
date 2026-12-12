using BiteRush.BLL.Services;
using Food_Delivery_System___BITERUSH.Models;
using Microsoft.AspNetCore.Mvc;

namespace Food_Delivery_System___BITERUSH.Controllers
{
    // Admin: customer accounts
    public class CustomersController : AdminControllerBase
    {
        private const int PageSize = 10;

        private readonly ICustomerService _customerService;
        private readonly IAuthService _authService;

        public CustomersController(ICustomerService customerService, IAuthService authService)
        {
            _customerService = customerService;
            _authService = authService;
        }

        // /Admin/Customers?search=ahmed&page=1
        [HttpGet]
        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            var customers = await _customerService.GetAllAsync(search);

            int totalPages = Math.Max(1, (int)Math.Ceiling(customers.Count / (double)PageSize));
            page = Math.Clamp(page, 1, totalPages);

            var model = new CustomersPageViewModel
            {
                Customers = customers.Skip((page - 1) * PageSize).Take(PageSize).ToList(),
                FilteredCount = customers.Count,
                Search = search,
                Page = page,
                TotalPages = totalPages
            };

            return View(model);
        }

        // Soft delete: same rules as when the customer deletes his own account
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            string? error = await _authService.DeleteAccountAsync(id);

            if (error != null)
                TempData["Error"] = error;
            else
                TempData["Success"] = "Customer account deleted.";

            return RedirectToAction("Index");
        }
    }
}
