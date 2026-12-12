using BiteRush.BLL.Services;
using Food_Delivery_System___BITERUSH.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace Food_Delivery_System___BITERUSH.Controllers
{
    public class HomeController : Controller
    {
        private readonly ICategoryService _categoryService;
        private readonly IProductService _productService;

        public HomeController(ICategoryService categoryService, IProductService productService)
        {
            _categoryService = categoryService;
            _productService = productService;
        }

        // Home page. The category buttons filter the Best Sellers: /?categoryId=2
        public async Task<IActionResult> Index(int? categoryId)
        {
            var model = new HomeViewModel
            {
                Categories = await _categoryService.GetAllAsync(),
                BestSellers = await _productService.GetBestSellersAsync(4, categoryId),
                SelectedCategoryId = categoryId
            };

            return View(model);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
