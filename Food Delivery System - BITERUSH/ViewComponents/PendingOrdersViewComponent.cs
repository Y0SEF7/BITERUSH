using BiteRush.BLL.Services;
using Microsoft.AspNetCore.Mvc;

namespace Food_Delivery_System___BITERUSH.ViewComponents
{
    // The yellow number next to "Orders" in the admin sidebar.
    // Used in _AdminLayout:  @await Component.InvokeAsync("PendingOrders")
    public class PendingOrdersViewComponent : ViewComponent
    {
        private readonly IDashboardService _dashboardService;

        public PendingOrdersViewComponent(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            int pending = await _dashboardService.GetPendingCountAsync();
            return View(pending);      // Views/Shared/Components/PendingOrders/Default.cshtml
        }
    }
}
