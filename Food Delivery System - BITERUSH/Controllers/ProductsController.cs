using BiteRush.BLL.DTOs;
using BiteRush.BLL.Services;
using Food_Delivery_System___BITERUSH.Helpers;
using Food_Delivery_System___BITERUSH.Models;
using Microsoft.AspNetCore.Mvc;

namespace Food_Delivery_System___BITERUSH.Controllers
{
    public class ProductsController : AdminControllerBase
    {
        private const int PageSize = 10;

        private readonly IProductService _productService;
        private readonly ICategoryService _categoryService;
        private readonly ProductImageStore _images;

        public ProductsController(IProductService productService, ICategoryService categoryService, ProductImageStore images)
        {
            _productService = productService;
            _categoryService = categoryService;
            _images = images;
        }

        // ---------- List ----------

        // /Admin/Products?categoryId=2&search=pizza&page=1
        [HttpGet]
        public async Task<IActionResult> Index(int? categoryId, string? search, int page = 1)
        {
            // Search + filter + paging run in the database (BLL -> DAL)
            var result = await _productService.GetAdminPageAsync(categoryId, search, page, PageSize);

            var model = new ProductsPageViewModel
            {
                Categories = await _categoryService.GetAllAsync(),
                CountByCategory = result.CountByCategory,
                AllCount = result.AllCount,
                Products = result.Items,
                FilteredCount = result.TotalCount,
                SelectedCategoryId = categoryId,
                Search = search,
                Page = result.Page,
                TotalPages = result.TotalPages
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
            dto.ImagePath = null;
            await ValidateImageAsync(image);

            if (ModelState.IsValid)
            {
                // The picture is written only now (form is valid), and removed again if saving fails
                string? newImage = await SaveImageAsync(image);
                dto.ImagePath = newImage;

                string? error = await TrySaveAsync(() => _productService.AddAsync(dto), newImage);
                if (error == null)
                {
                    TempData["Success"] = "Product added.";
                    return RedirectToAction("Index");
                }
                ModelState.AddModelError("", error);
                dto.ImagePath = null;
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
            // The current picture comes from the database (not from the form)
            var current = await _productService.GetForEditAsync(id);
            if (current == null)
                return NotFound();

            dto.Id = id;
            dto.ImagePath = null;                    // null = keep the old picture
            await ValidateImageAsync(image);

            if (ModelState.IsValid)
            {
                string? newImage = await SaveImageAsync(image);
                dto.ImagePath = newImage;

                string? error = await TrySaveAsync(() => _productService.UpdateAsync(dto), newImage);
                if (error == null)
                {
                    // Replaced -> the old file is not needed anymore (if no other product uses it)
                    if (newImage != null)
                        await DeleteImageIfUnusedAsync(current.ImagePath);

                    TempData["Success"] = "Product updated.";
                    return RedirectToAction("Index");
                }
                ModelState.AddModelError("", error);
            }

            dto.ImagePath = current.ImagePath;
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
            var current = await _productService.GetForEditAsync(id);
            string? error = await _productService.DeleteAsync(id);

            if (error != null)
            {
                TempData["Error"] = error;
            }
            else
            {
                await DeleteImageIfUnusedAsync(current?.ImagePath);
                TempData["Success"] = "Product deleted.";
            }

            return RedirectToAction("Index");
        }

        // ---------- Helpers ----------

        private async Task LoadCategoriesAsync()
        {
            ViewBag.Categories = await _categoryService.GetAllAsync();
        }

        // Wrong picture -> error under the picture box
        private async Task ValidateImageAsync(IFormFile? image)
        {
            if (image == null || image.Length == 0)
                return;

            string? error = await _images.ValidateAsync(image);
            if (error != null)
                ModelState.AddModelError("ImagePath", error);
        }

        // Writes the uploaded picture (null if no picture was chosen)
        private async Task<string?> SaveImageAsync(IFormFile? image)
        {
            if (image == null || image.Length == 0)
                return null;

            return await _images.SaveAsync(image);
        }

        // Runs the save; if it fails (error message or exception) the new picture file is deleted
        private async Task<string?> TrySaveAsync(Func<Task<string?>> save, string? newImage)
        {
            try
            {
                string? error = await save();
                if (error != null)
                    _images.Delete(newImage);

                return error;
            }
            catch
            {
                _images.Delete(newImage);
                throw;
            }
        }

        private async Task DeleteImageIfUnusedAsync(string? imagePath)
        {
            if (!string.IsNullOrEmpty(imagePath) && !await _productService.IsImageUsedAsync(imagePath))
                _images.Delete(imagePath);
        }
    }
}
