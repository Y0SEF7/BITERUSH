using BiteRush.DAL.Context;
using BiteRush.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace BiteRush.DAL.Repositories
{
    public interface ICartRepository : IGenericRepository<CartItem>
    {
        Task<List<CartItem>> GetCustomerCartAsync(int customerId);               // with Product info
        Task<CartItem?> GetItemAsync(int customerId, int productId);
        Task<int> CountItemsAsync(int customerId);                           // badge on the cart icon
        Task ClearAsync(int customerId);                                     // deleting the account (saved with SaveChanges)

        // ---------- Run in SQL at once (no SaveChanges), safe when two requests come together ----------
        // They return the number of rows changed. Each one is ONE SQL statement, so two clicks can't
        // overwrite each other (e.g. both read 1 and both write 2): SQL does "Quantity = Quantity + 1".
        Task<int> IncreaseQuantityAsync(int customerId, int productId);              // Quantity + 1
        Task<int> DecreaseQuantityAsync(int customerId, int productId);              // Quantity - 1 (only if Quantity > 1)
        Task<int> DeleteItemAsync(int customerId, int productId, int? onlyIfQuantity = null);
        Task<int> DeleteAllAsync(int customerId);
    }

    public class CartRepository : GenericRepository<CartItem>, ICartRepository
    {
        public CartRepository(BiteRushDbContext context) : base(context) { }

        // Read only (AsNoTracking): to change an item use GetItemAsync
        public Task<List<CartItem>> GetCustomerCartAsync(int customerId) =>
            _set.AsNoTracking()
                .Include(ci => ci.Product)
                .Where(ci => ci.CustomerId == customerId)
                .OrderBy(ci => ci.AddedAt)
                .ToListAsync();

        public Task<CartItem?> GetItemAsync(int customerId, int productId) =>
            _set.FirstOrDefaultAsync(ci => ci.CustomerId == customerId && ci.ProductId == productId);

        public async Task<int> CountItemsAsync(int customerId) =>
            await _set.Where(ci => ci.CustomerId == customerId).SumAsync(ci => (int?)ci.Quantity) ?? 0;

        public async Task ClearAsync(int customerId)
        {
            var items = await _set.Where(ci => ci.CustomerId == customerId).ToListAsync();
            _set.RemoveRange(items);
        }

        public Task<int> IncreaseQuantityAsync(int customerId, int productId) =>
            _set.Where(ci => ci.CustomerId == customerId && ci.ProductId == productId)
                .ExecuteUpdateAsync(s => s.SetProperty(ci => ci.Quantity, ci => ci.Quantity + 1));

        public Task<int> DecreaseQuantityAsync(int customerId, int productId) =>
            _set.Where(ci => ci.CustomerId == customerId && ci.ProductId == productId && ci.Quantity > 1)
                .ExecuteUpdateAsync(s => s.SetProperty(ci => ci.Quantity, ci => ci.Quantity - 1));

        // onlyIfQuantity: delete the row only if its quantity is still this number
        // (Checkout deletes exactly what it read; "-" on the last piece deletes only if it is still 1)
        public Task<int> DeleteItemAsync(int customerId, int productId, int? onlyIfQuantity = null) =>
            _set.Where(ci => ci.CustomerId == customerId && ci.ProductId == productId
                          && (onlyIfQuantity == null || ci.Quantity == onlyIfQuantity))
                .ExecuteDeleteAsync();

        public Task<int> DeleteAllAsync(int customerId) =>
            _set.Where(ci => ci.CustomerId == customerId).ExecuteDeleteAsync();
    }
}
