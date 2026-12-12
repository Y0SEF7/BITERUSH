using BiteRush.BLL.DTOs;
using BiteRush.BLL.Services;
using Food_Delivery_System___BITERUSH.Models;
using Microsoft.AspNetCore.Mvc;

namespace Food_Delivery_System___BITERUSH.Controllers
{
    public class CategoriesController : AdminControllerBase
    {
        private readonly ICategoryService _categoryService;

        public CategoriesController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        // /Admin/Categories                 -> list + "Add new category" form
        // /Admin/Categories?editId=3        -> the form edits category 3
        // /Admin/Categories?deleteId=3      -> shows the "Delete?" box for category 3
        [HttpGet]
        public async Task<IActionResult> Index(string? search, int? editId, int? deleteId)
        {
            var model = new CategoriesPageViewModel
            {
                Categories = await _categoryService.GetAllAsync(search),
                Search = search
            };

            if (editId.HasValue)
                model.Form = await _categoryService.GetForEditAsync(editId.Value) ?? new CategoryFormDto();

            if (deleteId.HasValue)
                model.ToDelete = model.Categories.FirstOrDefault(c => c.Id == deleteId.Value);

            return View(model);
        }

        // Add (Id is empty) or edit (Id has a value)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save([Bind(Prefix = "Form")] CategoryFormDto form)
        {
            if (ModelState.IsValid)
            {
                string? error = form.Id == null
                    ? await _categoryService.AddAsync(form)
                    : await _categoryService.UpdateAsync(form);

                if (error == null)
                {
                    TempData["Success"] = form.Id == null ? "Category added." : "Category updated.";
                    return RedirectToAction("Index");
                }

                ModelState.AddModelError("", error);
            }

            // Something is wrong -> show the page again with the typed values
            var model = new CategoriesPageViewModel
            {
                Categories = await _categoryService.GetAllAsync(),
                Form = form
            };
            return View("Index", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            string? error = await _categoryService.DeleteAsync(id);

            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction("Index", new { deleteId = id });
            }

            TempData["Success"] = "Category deleted.";
            return RedirectToAction("Index");
        }
    }
}
