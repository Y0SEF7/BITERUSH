using System.Security.Claims;
using BiteRush.BLL;
using BiteRush.BLL.Services;
using Food_Delivery_System___BITERUSH.Models;
using Microsoft.AspNetCore.Mvc;

namespace Food_Delivery_System___BITERUSH.Controllers
{
    public class MenuController : Controller
    {
        private readonly ICategoryService _categoryService;
        private readonly IProductService _productService;
        private readonly ICartService _cartService;

        public MenuController(ICategoryService categoryService, IProductService productService, ICartService cartService)
        {
            _categoryService = categoryService;
            _productService = productService;
            _cartService = cartService;
        }

        // Menu page. Example URLs: /Menu?categoryId=2   /Menu?search=pizza   /Menu?sort=price-low
        public async Task<IActionResult> Index(int? categoryId, string? search, string? sort)
        {
            var model = new MenuViewModel
            {
                Categories = await _categoryService.GetAllAsync(),
                Products = await _productService.GetMenuAsync(categoryId, search, sort),
                SelectedCategoryId = categoryId,
                Search = search,
                Sort = sort
            };

            // A customer sees how many of each product are in his cart (- 2 +) and the cart bar
            if (User.IsInRole(Roles.Customer))
            {
                int customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                model.Cart = await _cartService.GetCartAsync(customerId);
                model.CartQuantities = model.Cart.Items.ToDictionary(i => i.ProductId, i => i.Quantity);
            }

            return View(model);
        }
    }
}
