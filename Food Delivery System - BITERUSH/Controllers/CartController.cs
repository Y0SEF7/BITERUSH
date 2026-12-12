using System.Security.Claims;
using BiteRush.BLL;
using BiteRush.BLL.DTOs;
using BiteRush.BLL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Food_Delivery_System___BITERUSH.Controllers
{
    // Cart + Checkout (customers only)
    [Authorize(Roles = Roles.Customer)]
    public class CartController : Controller
    {
        private readonly ICartService _cartService;
        private readonly IOrderService _orderService;

        public CartController(ICartService cartService, IOrderService orderService)
        {
            _cartService = cartService;
            _orderService = orderService;
        }

        // The logged-in customer's id (saved in the login cookie)
        private int CustomerId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // ---------- Cart page ----------

        // /Cart
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var cart = await _cartService.GetCartAsync(CustomerId);
            return View(cart);
        }

        // ---------- Buttons (Menu, Home and Cart pages) ----------
        // returnUrl = the page that has the button, so we go back to it

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, string? returnUrl)
        {
            string? error = await _cartService.AddAsync(CustomerId, productId);
            if (error != null)
                TempData["Error"] = error;

            return GoBack(returnUrl);
        }

        // change = +1 or -1
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Change(int productId, int change, string? returnUrl)
        {
            if (change > 0)
            {
                string? error = await _cartService.AddAsync(CustomerId, productId);
                if (error != null)
                    TempData["Error"] = error;
            }
            else
            {
                await _cartService.ChangeQuantityAsync(CustomerId, productId, -1);
            }

            return GoBack(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int productId)
        {
            await _cartService.RemoveAsync(CustomerId, productId);
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Clear()
        {
            await _cartService.ClearAsync(CustomerId);
            return RedirectToAction("Index");
        }

        // ---------- Checkout ----------

        // /Cart/Checkout
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var cart = await _cartService.GetCartAsync(CustomerId);
            if (cart.Items.Count == 0)
                return RedirectToAction("Index");

            ViewBag.Cart = cart;
            var form = await _orderService.GetCheckoutFormAsync(CustomerId);   // filled with his saved address
            return View(form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutDto dto)
        {
            if (ModelState.IsValid)
            {
                var result = await _orderService.PlaceOrderAsync(CustomerId, dto);
                if (result.Error == null)
                    return RedirectToAction("Details", "MyOrders", new { id = result.OrderId });

                ModelState.AddModelError("", result.Error);
            }

            // Something is wrong -> show the form again with the typed values
            var cart = await _cartService.GetCartAsync(CustomerId);
            if (cart.Items.Count == 0)
                return RedirectToAction("Index");

            ViewBag.Cart = cart;
            return View(dto);
        }

        private IActionResult GoBack(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index");
        }
    }
}
