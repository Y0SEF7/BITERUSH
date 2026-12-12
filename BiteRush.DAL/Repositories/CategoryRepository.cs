using BiteRush.DAL.Context;
using BiteRush.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace BiteRush.DAL.Repositories
{
    public interface ICategoryRepository : IGenericRepository<Category>
    {
        Task<List<Category>> GetAllWithProductsAsync();                  // for the product count column
        Task<bool> NameExistsAsync(string nameEn, string nameAr, int? exceptCategoryId = null);
        Task<bool> HasProductsAsync(int categoryId);                     // block delete if true
    }

    public class CategoryRepository : GenericRepository<Category>, ICategoryRepository
    {
        public CategoryRepository(BiteRushDbContext context) : base(context) { }

        public Task<List<Category>> GetAllWithProductsAsync() =>
            _set.Include(c => c.Products).OrderBy(c => c.CategoryId).ToListAsync();

        public Task<bool> NameExistsAsync(string nameEn, string nameAr, int? exceptCategoryId = null) =>
            _set.AnyAsync(c => (c.NameEn == nameEn || c.NameAr == nameAr)
                            && (exceptCategoryId == null || c.CategoryId != exceptCategoryId));

        public Task<bool> HasProductsAsync(int categoryId) =>
            _context.Products.AnyAsync(p => p.CategoryId == categoryId);
    }
}
