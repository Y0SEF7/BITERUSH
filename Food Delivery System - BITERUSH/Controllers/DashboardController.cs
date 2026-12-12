using BiteRush.BLL.Services;
using Microsoft.AspNetCore.Mvc;

namespace Food_Delivery_System___BITERUSH.Controllers
{
    public class DashboardController : AdminControllerBase
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        // /Admin/Dashboard
        public async Task<IActionResult> Index()
        {
            var model = await _dashboardService.GetAsync();
            return View(model);
        }
    }
}
