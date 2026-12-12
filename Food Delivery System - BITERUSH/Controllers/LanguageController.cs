using Food_Delivery_System___BITERUSH.Helpers;
using Microsoft.AspNetCore.Mvc;

namespace Food_Delivery_System___BITERUSH.Controllers
{
    // The EN / عربي buttons: /Language/Set?lang=ar&returnUrl=/Menu
    public class LanguageController : Controller
    {
        [HttpGet]
        public IActionResult Set(string lang, string? returnUrl)
        {
            Response.Cookies.Append(Lang.CookieName, lang == "ar" ? "ar" : "en",
                new CookieOptions { Expires = DateTimeOffset.Now.AddYears(1), IsEssential = true });

            // Go back to the same page (only pages inside our site)
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }
    }
}
