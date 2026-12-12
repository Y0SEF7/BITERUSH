using BiteRush.DAL.Context;
using BiteRush.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace BiteRush.DAL.Repositories
{
    public interface IProductRepository : IGenericRepository<Product>
    {
        Task<List<Product>> GetAllWithCategoryAsync(int? categoryId = null, string? search = null, bool onlyAvailable = false);
        Task<Product?> GetWithCategoryAsync(int productId);
        Task<bool> IsInAnyOrderAsync(int productId);                     // block delete if true
        Task<List<Product>> GetBestSellersAsync(int count, int? categoryId = null);   // Home page
    }

    public class ProductRepository : GenericRepository<Product>, IProductRepository
    {
        public ProductRepository(BiteRushDbContext context) : base(context) { }

        public Task<List<Product>> GetAllWithCategoryAsync(int? categoryId = null, string? search = null, bool onlyAvailable = false)
        {
            IQueryable<Product> query = _set.Include(p => p.Category);

            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId.Value);

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(p => p.NameEn.Contains(search) || p.NameAr.Contains(search));

            if (onlyAvailable)
                query = query.Where(p => p.IsAvailable);

            return query.OrderBy(p => p.ProductId).ToListAsync();
        }

        public Task<Product?> GetWithCategoryAsync(int productId) =>
            _set.Include(p => p.Category).FirstOrDefaultAsync(p => p.ProductId == productId);

        // The most ordered products (by total quantity). Products never ordered come last.
        public async Task<List<Product>> GetBestSellersAsync(int count, int? categoryId = null)
        {
            IQueryable<Product> query = _set.Include(p => p.Category)
                                             .Include(p => p.OrderItems);   // to count how many were sold

            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId.Value);

            return await query
                .OrderByDescending(p => p.OrderItems.Sum(oi => (int?)oi.Quantity) ?? 0)
                .ThenBy(p => p.ProductId)
                .Take(count)
                .ToListAsync();
        }

        public Task<bool> IsInAnyOrderAsync(int productId) =>
            _context.OrderItems.AnyAsync(oi => oi.ProductId == productId);
    }
}
