using BiteRush.BLL.DTOs;
using BiteRush.DAL.Entities;
using BiteRush.DAL.Repositories;

namespace BiteRush.BLL.Services
{
    public interface ICategoryService
    {
        Task<List<CategoryDto>> GetAllAsync(string? search = null);     // with product count + picture
        Task<CategoryFormDto?> GetForEditAsync(int id);
        Task<string?> AddAsync(CategoryFormDto dto);                     // null = success, otherwise the error message
        Task<string?> UpdateAsync(CategoryFormDto dto);
        Task<string?> DeleteAsync(int id);
    }

    public class CategoryService : ICategoryService
    {
        private readonly ICategoryRepository _categories;
        private readonly IUnitOfWork _unitOfWork;

        public CategoryService(ICategoryRepository categories, IUnitOfWork unitOfWork)
        {
            _categories = categories;
            _unitOfWork = unitOfWork;
        }

        public async Task<List<CategoryDto>> GetAllAsync(string? search = null)
        {
            var categories = await _categories.GetAllWithProductsAsync();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                categories = categories
                    .Where(c => c.NameEn.Contains(search, StringComparison.OrdinalIgnoreCase) || c.NameAr.Contains(search))
                    .ToList();
            }

            return categories
                .OrderBy(c => c.CategoryId)
                .Select(c => new CategoryDto
                {
                    Id = c.CategoryId,
                    NameEn = c.NameEn,
                    NameAr = c.NameAr,
                    ProductCount = c.Products.Count,
                    ImagePath = c.Products.Where(p => p.ImagePath != null).Select(p => p.ImagePath).FirstOrDefault()
                })
                .ToList();
        }

        public async Task<CategoryFormDto?> GetForEditAsync(int id)
        {
            var category = await _categories.GetByIdAsync(id);
            if (category == null)
                return null;

            return new CategoryFormDto { Id = category.CategoryId, NameEn = category.NameEn, NameAr = category.NameAr };
        }

        public async Task<string?> AddAsync(CategoryFormDto dto)
        {
            string nameEn = dto.NameEn.Trim();
            string nameAr = dto.NameAr.Trim();

            if (await _categories.NameExistsAsync(nameEn, nameAr))
                return "A category with this name already exists.";

            await _categories.AddAsync(new Category { NameEn = nameEn, NameAr = nameAr });
            await _unitOfWork.SaveChangesAsync();
            return null;
        }

        public async Task<string?> UpdateAsync(CategoryFormDto dto)
        {
            var category = await _categories.GetByIdAsync(dto.Id!.Value);
            if (category == null)
                return "Category not found.";

            string nameEn = dto.NameEn.Trim();
            string nameAr = dto.NameAr.Trim();

            if (await _categories.NameExistsAsync(nameEn, nameAr, category.CategoryId))
                return "A category with this name already exists.";

            category.NameEn = nameEn;
            category.NameAr = nameAr;
            _categories.Update(category);
            await _unitOfWork.SaveChangesAsync();
            return null;
        }

        public async Task<string?> DeleteAsync(int id)
        {
            var category = await _categories.GetByIdAsync(id);
            if (category == null)
                return "Category not found.";

            // The database also blocks this (Restrict), here we give a clear message
            if (await _categories.HasProductsAsync(id))
                return "This category has products. Move them to another category or delete them first.";

            _categories.Remove(category);
            await _unitOfWork.SaveChangesAsync();
            return null;
        }
    }
}
