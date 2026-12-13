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
            // Search + paging run in the database (BLL -> DAL)
            var result = await _customerService.GetPageAsync(search, page, PageSize);

            var model = new CustomersPageViewModel
            {
                Customers = result.Items,
                FilteredCount = result.TotalCount,
                Search = search,
                Page = result.Page,
                TotalPages = result.TotalPages
            };

            return View(model);
        }

        // Soft delete: same rules as when the customer deletes his own account.
        // His login stops working at once (the cookie is checked on every request, see Program.cs)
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
