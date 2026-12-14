using BiteRush.BLL.DTOs;
using BiteRush.DAL.Entities;
using BiteRush.DAL.Repositories;
using Microsoft.EntityFrameworkCore;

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
            // Search + product count + picture run in SQL (BLL -> DAL)
            var rows = await _categories.GetSummariesAsync(search);

            return rows
                .Select(r => new CategoryDto
                {
                    Id = r.Category.CategoryId,
                    NameEn = r.Category.NameEn,
                    NameAr = r.Category.NameAr,
                    ProductCount = r.ProductCount,
                    ImagePath = r.ImagePath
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
            return await SaveAsync("A category with this name already exists.");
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
            return await SaveAsync("A category with this name already exists.");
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
            return await SaveAsync("This category has products. Move them to another category or delete them first.");
        }

        // SaveChanges -> null, or the message if the database refused the change
        // (unique category names, or a product was added to the category at the same moment)
        private async Task<string?> SaveAsync(string errorMessage)
        {
            try
            {
                await _unitOfWork.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateException)
            {
                return errorMessage;
            }
        }
    }
}
