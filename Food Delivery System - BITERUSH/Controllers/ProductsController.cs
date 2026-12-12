using BiteRush.BLL.DTOs;
using BiteRush.BLL.Services;
using Food_Delivery_System___BITERUSH.Models;
using Microsoft.AspNetCore.Mvc;

namespace Food_Delivery_System___BITERUSH.Controllers
{
    public class ProductsController : AdminControllerBase
    {
        private const int PageSize = 10;
        private const long MaxImageSize = 2 * 1024 * 1024;       // 2 MB

        private readonly IProductService _productService;
        private readonly ICategoryService _categoryService;
        private readonly IWebHostEnvironment _environment;

        public ProductsController(IProductService productService, ICategoryService categoryService, IWebHostEnvironment environment)
        {
            _productService = productService;
            _categoryService = categoryService;
            _environment = environment;
        }

        // ---------- List ----------

        // /Admin/Products?categoryId=2&search=pizza&page=1
        [HttpGet]
        public async Task<IActionResult> Index(int? categoryId, string? search, int page = 1)
        {
            var all = await _productService.GetAdminListAsync(search);
            var filtered = categoryId.HasValue ? all.Where(p => p.CategoryId == categoryId.Value).ToList() : all;

            int totalPages = Math.Max(1, (int)Math.Ceiling(filtered.Count / (double)PageSize));
            page = Math.Clamp(page, 1, totalPages);

            var model = new ProductsPageViewModel
            {
                Categories = await _categoryService.GetAllAsync(),
                CountByCategory = all.GroupBy(p => p.CategoryId).ToDictionary(g => g.Key, g => g.Count()),
                AllCount = all.Count,
                Products = filtered.Skip((page - 1) * PageSize).Take(PageSize).ToList(),
                FilteredCount = filtered.Count,
                SelectedCategoryId = categoryId,
                Search = search,
                Page = page,
                TotalPages = totalPages
            };

            return View(model);
        }

        // ---------- Add ----------

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadCategoriesAsync();
            return View("Form", new ProductFormDto());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductFormDto dto, IFormFile? image)
        {
            await SaveImageAsync(image, dto);

            if (ModelState.IsValid)
            {
                string? error = await _productService.AddAsync(dto);
                if (error == null)
                {
                    TempData["Success"] = "Product added.";
                    return RedirectToAction("Index");
                }
                ModelState.AddModelError("", error);
            }

            await LoadCategoriesAsync();
            return View("Form", dto);
        }

        // ---------- Edit ----------

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var dto = await _productService.GetForEditAsync(id);
            if (dto == null)
                return NotFound();

            await LoadCategoriesAsync();
            return View("Form", dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductFormDto dto, IFormFile? image)
        {
            dto.Id = id;
            string? oldImage = dto.ImagePath;        // the current picture (hidden input)
            dto.ImagePath = null;                    // null = keep the old picture
            await SaveImageAsync(image, dto);

            if (ModelState.IsValid)
            {
                string? error = await _productService.UpdateAsync(dto);
                if (error == null)
                {
                    TempData["Success"] = "Product updated.";
                    return RedirectToAction("Index");
                }
                ModelState.AddModelError("", error);
            }

            dto.ImagePath ??= oldImage;
            await LoadCategoriesAsync();
            return View("Form", dto);
        }

        // ---------- Available on / off (the switch in the table) ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleAvailability(int id, bool isAvailable, string? returnUrl)
        {
            string? error = await _productService.SetAvailabilityAsync(id, isAvailable);
            if (error != null)
                TempData["Error"] = error;

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index");
        }

        // ---------- Delete ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            string? error = await _productService.DeleteAsync(id);

            if (error != null)
                TempData["Error"] = error;
            else
                TempData["Success"] = "Product deleted.";

            return RedirectToAction("Index");
        }

        // ---------- Helpers ----------

        private async Task LoadCategoriesAsync()
        {
            ViewBag.Categories = await _categoryService.GetAllAsync();
        }

        // Checks the uploaded picture and saves it in wwwroot/images/products
        private async Task SaveImageAsync(IFormFile? image, ProductFormDto dto)
        {
            if (image == null || image.Length == 0)
                return;

            string extension = Path.GetExtension(image.FileName).ToLower();
            if (extension != ".png" && extension != ".jpg" && extension != ".jpeg")
            {
                ModelState.AddModelError("ImagePath", "The picture must be PNG or JPG.");
                return;
            }

            if (image.Length > MaxImageSize)
            {
                ModelState.AddModelError("ImagePath", "The picture must be 2 MB or less.");
                return;
            }

            string folder = Path.Combine(_environment.WebRootPath, "images", "products");
            Directory.CreateDirectory(folder);

            string fileName = Guid.NewGuid().ToString("N") + extension;
            using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
            {
                await image.CopyToAsync(stream);
            }

            dto.ImagePath = "/images/products/" + fileName;
        }
    }
}
