using BiteRush.BLL;
using BiteRush.BLL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Food_Delivery_System___BITERUSH.Controllers
{
    // Base class for every admin page:
    //  - only the admin can open it
    //  - URLs start with /Admin  (e.g. /Admin/Products/Edit/5)
    //  - fills the "pending orders" number shown in the sidebar
    [Authorize(Roles = Roles.Admin)]
    [Route("Admin/[controller]/{action=Index}/{id?}")]
    public abstract class AdminControllerBase : Controller
    {
        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var dashboardService = HttpContext.RequestServices.GetRequiredService<IDashboardService>();
            ViewData["PendingOrders"] = await dashboardService.GetPendingCountAsync();

            await next();
        }
    }
}
