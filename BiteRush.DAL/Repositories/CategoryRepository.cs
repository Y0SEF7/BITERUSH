using BiteRush.DAL.Context;
using BiteRush.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace BiteRush.DAL.Repositories
{
    public interface ICategoryRepository : IGenericRepository<Category>
    {
        // Every category + its number of products + one product picture (search runs in SQL, products are NOT loaded)
        Task<List<(Category Category, int ProductCount, string? ImagePath)>> GetSummariesAsync(string? search);
        Task<bool> NameExistsAsync(string nameEn, string nameAr, int? exceptCategoryId = null);
        Task<bool> HasProductsAsync(int categoryId);                     // block delete if true
    }

    public class CategoryRepository : GenericRepository<Category>, ICategoryRepository
    {
        public CategoryRepository(BiteRushDbContext context) : base(context) { }

        public async Task<List<(Category Category, int ProductCount, string? ImagePath)>> GetSummariesAsync(string? search)
        {
            IQueryable<Category> query = _set.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(c => c.NameEn.Contains(search) || c.NameAr.Contains(search));
            }

            // COUNT + the first picture are sub-queries inside the same SQL SELECT
            var rows = await query
                .OrderBy(c => c.CategoryId)
                .Select(c => new
                {
                    Category = c,
                    ProductCount = c.Products.Count(),
                    ImagePath = c.Products.Where(p => p.ImagePath != null)
                                          .OrderBy(p => p.ProductId)
                                          .Select(p => p.ImagePath)
                                          .FirstOrDefault()
                })
                .ToListAsync();

            return rows.Select(r => (r.Category, r.ProductCount, r.ImagePath)).ToList();
        }

        public Task<bool> NameExistsAsync(string nameEn, string nameAr, int? exceptCategoryId = null) =>
            _set.AnyAsync(c => (c.NameEn == nameEn || c.NameAr == nameAr)
                            && (exceptCategoryId == null || c.CategoryId != exceptCategoryId));

        public Task<bool> HasProductsAsync(int categoryId) =>
            _context.Products.AnyAsync(p => p.CategoryId == categoryId);
    }
}
