using BiteRush.DAL.Context;
using BiteRush.DAL.Entities;
using BiteRush.DAL.Enums;
using Microsoft.EntityFrameworkCore;

namespace BiteRush.DAL.Repositories
{
    public interface IProductRepository : IGenericRepository<Product>
    {
        // ---------- Read only (AsNoTracking) ----------
        Task<List<Product>> GetAllWithCategoryAsync(int? categoryId = null, string? search = null, bool onlyAvailable = false);   // Menu
        Task<List<Product>> GetBestSellersAsync(int count, int? categoryId = null);   // Home + Dashboard (most sold first)
        Task<Dictionary<int, int>> GetSoldQuantitiesAsync();                          // ProductId -> quantity sold (cancelled orders not counted)

        // ---------- Admin Products page (search + filter + paging run in SQL) ----------
        Task<List<Product>> GetPageAsync(int? categoryId, string? search, int skip, int take);
        Task<int> CountAsync(int? categoryId, string? search);
        Task<Dictionary<int, int>> CountByCategoryAsync(string? search);             // CategoryId -> number of products

        Task<Product?> GetWithCategoryAsync(int productId);
        Task<bool> IsInAnyOrderAsync(int productId);                                  // block delete if true
        Task<bool> IsImageUsedAsync(string imagePath);                                // delete the picture file only if no product uses it

        // Checkout: locks the product row until the order's transaction ends, but only if the price is still
        // the one we read and the product is still available. false = it changed -> stop the checkout.
        Task<bool> LockIfUnchangedAsync(int productId, decimal price);
    }

    public class ProductRepository : GenericRepository<Product>, IProductRepository
    {
        public ProductRepository(BiteRushDbContext context) : base(context) { }

        // Search (English / Arabic name or category name) + category + available filters -> SQL WHERE
        private IQueryable<Product> Filter(int? categoryId, string? search, bool onlyAvailable = false)
        {
            IQueryable<Product> query = _set.AsNoTracking().Include(p => p.Category);

            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId.Value);

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(p => p.NameEn.Contains(search) || p.NameAr.Contains(search)
                                      || p.Category.NameEn.Contains(search) || p.Category.NameAr.Contains(search));
            }

            if (onlyAvailable)
                query = query.Where(p => p.IsAvailable);

            return query;
        }

        public Task<List<Product>> GetAllWithCategoryAsync(int? categoryId = null, string? search = null, bool onlyAvailable = false) =>
            Filter(categoryId, search, onlyAvailable).OrderBy(p => p.ProductId).ToListAsync();

        // Sorted by the quantity sold (from a SQL sub-query), the order items are NOT loaded
        public Task<List<Product>> GetBestSellersAsync(int count, int? categoryId = null) =>
            Filter(categoryId, null)
                .OrderByDescending(p => p.OrderItems
                                         .Where(oi => oi.Order.Status != OrderStatus.Cancelled)
                                         .Sum(oi => (int?)oi.Quantity) ?? 0)
                .ThenBy(p => p.ProductId)
                .Take(count)
                .ToListAsync();

        // GROUP BY ProductId in SQL -> only two numbers per product come back
        public Task<Dictionary<int, int>> GetSoldQuantitiesAsync() =>
            _context.OrderItems
                .Where(oi => oi.Order.Status != OrderStatus.Cancelled)
                .GroupBy(oi => oi.ProductId)
                .Select(g => new { ProductId = g.Key, Sold = g.Sum(oi => oi.Quantity) })
                .ToDictionaryAsync(x => x.ProductId, x => x.Sold);

        public Task<List<Product>> GetPageAsync(int? categoryId, string? search, int skip, int take) =>
            Filter(categoryId, search)
                .OrderBy(p => p.ProductId)
                .Skip(skip)
                .Take(take)
                .ToListAsync();

        public Task<int> CountAsync(int? categoryId, string? search) =>
            Filter(categoryId, search).CountAsync();

        public Task<Dictionary<int, int>> CountByCategoryAsync(string? search) =>
            Filter(null, search)
                .GroupBy(p => p.CategoryId)
                .Select(g => new { CategoryId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CategoryId, x => x.Count);

        public Task<Product?> GetWithCategoryAsync(int productId) =>
            _set.Include(p => p.Category).FirstOrDefaultAsync(p => p.ProductId == productId);

        public Task<bool> IsInAnyOrderAsync(int productId) =>
            _context.OrderItems.AnyAsync(oi => oi.ProductId == productId);

        public Task<bool> IsImageUsedAsync(string imagePath) =>
            _set.AnyAsync(p => p.ImagePath == imagePath);

        // An UPDATE that changes nothing (IsAvailable = true on an available product) but makes SQL Server
        // lock the row: another UPDATE of this product (the admin changing the price or turning it off)
        // has to wait until the order is saved. The WHERE checks the product didn't change since we read it.
        public async Task<bool> LockIfUnchangedAsync(int productId, decimal price)
        {
            int rows = await _set
                .Where(p => p.ProductId == productId && p.Price == price && p.IsAvailable)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsAvailable, true));

            return rows == 1;
        }
    }
}
