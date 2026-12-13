using BiteRush.BLL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Food_Delivery_System___BITERUSH.Controllers
{
    // Base class for every admin page:
    //  - only the admin can open it
    //  - URLs start with /Admin  (e.g. /Admin/Products/Edit/5)
    // (the "pending orders" number in the sidebar comes from the PendingOrders view component)
    [Authorize(Roles = Roles.Admin)]
    [Route("Admin/[controller]/{action=Index}/{id?}")]
    public abstract class AdminControllerBase : Controller
    {
    }
}
