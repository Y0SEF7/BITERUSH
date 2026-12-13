using System.Security.Claims;
using BiteRush.BLL;
using BiteRush.BLL.DTOs;
using BiteRush.BLL.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Food_Delivery_System___BITERUSH.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAuthService _authService;
        private readonly ICustomerService _customerService;

        public AccountController(IAuthService authService, ICustomerService customerService)
        {
            _authService = authService;
            _customerService = customerService;
        }

        // ---------- Register (customers only) ----------

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity!.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterDto dto)
        {
            if (!ModelState.IsValid)
                return View(dto);

            string? error = await _authService.RegisterAsync(dto);
            if (error != null)
            {
                ModelState.AddModelError("", error);
                return View(dto);
            }

            TempData["Success"] = "Your account was created. You can log in now.";
            return RedirectToAction("Login");
        }

        // ---------- Login (admin and customer) ----------

        // returnUrl = the page the user tried to open before logging in
        // tooMany   = true when the login rate limit was reached (see Program.cs)
        [HttpGet]
        public IActionResult Login(string? returnUrl, bool tooMany = false)
        {
            if (User.Identity!.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            if (tooMany)
                ModelState.AddModelError("", "Too many login attempts. Please wait a minute and try again.");

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // Max 5 tries per minute from the same IP address ("login" policy in Program.cs)
        [HttpPost]
        [EnableRateLimiting("login")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginDto dto, string? returnUrl)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
                return View(dto);

            LoggedInUserDto? user = await _authService.LoginAsync(dto);
            if (user == null)
            {
                ModelState.AddModelError("", "Wrong email or password.");
                return View(dto);
            }

            await SignInAsync(user, dto.RememberMe);

            // Go back to the page he tried to open (only pages inside our site)
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            // The admin goes to his dashboard, the customer goes to the Home page
            if (user.Role == Roles.Admin)
                return RedirectToAction("Index", "Dashboard");

            return RedirectToAction("Index", "Home");
        }

        // ---------- Logout ----------

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        // ---------- My Account (customers only) ----------

        [HttpGet]
        [Authorize(Roles = Roles.Customer)]
        public async Task<IActionResult> MyAccount()
        {
            var dto = await _customerService.GetAccountAsync(CustomerId);
            if (dto == null)
                return NotFound();

            return View(dto);
        }

        [HttpPost]
        [Authorize(Roles = Roles.Customer)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MyAccount(AccountDto dto)
        {
            if (ModelState.IsValid)
            {
                string? error = await _customerService.UpdateAccountAsync(CustomerId, dto);
                if (error == null)
                {
                    // The name / email in the login cookie must change too -> log in again with the new data
                    // (keep the same "Remember me" choice)
                    var current = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    bool rememberMe = current.Properties?.IsPersistent ?? false;

                    await SignInAsync(new LoggedInUserDto
                    {
                        Id = CustomerId,
                        FullName = dto.FullName.Trim(),
                        Email = dto.Email.Trim().ToLower(),
                        Role = Roles.Customer
                    }, rememberMe);

                    TempData["Success"] = "Your changes were saved.";
                    return RedirectToAction("MyAccount");
                }

                ModelState.AddModelError("", error);
            }

            // Something is wrong -> show the form again (the left card needs the saved numbers)
            var saved = await _customerService.GetAccountAsync(CustomerId);
            if (saved != null)
            {
                dto.CreatedAt = saved.CreatedAt;
                dto.OrdersCount = saved.OrdersCount;
                dto.DeliveredCount = saved.DeliveredCount;
                dto.ActiveCount = saved.ActiveCount;
            }
            return View(dto);
        }

        // ---------- Delete account (customers only) ----------

        [HttpGet]
        [Authorize(Roles = Roles.Customer)]
        public IActionResult DeleteAccount()
        {
            return View();
        }

        [HttpPost]
        [Authorize(Roles = Roles.Customer)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAccountConfirmed()
        {
            string? error = await _authService.DeleteAccountAsync(CustomerId);
            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction("DeleteAccount");
            }

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Success"] = "Your account was deleted.";
            return RedirectToAction("Index", "Home");
        }

        // ---------- Shown when a user opens a page that isn't for his role ----------

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // ---------- Helpers ----------

        // The logged-in customer's id (saved in the login cookie)
        private int CustomerId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // Save the user's data in the login cookie
        private async Task SignInAsync(LoggedInUserDto user, bool isPersistent)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            // isPersistent = "Remember me" -> the cookie stays after closing the browser
            var properties = new AuthenticationProperties { IsPersistent = isPersistent };
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), properties);
        }
    }
}
