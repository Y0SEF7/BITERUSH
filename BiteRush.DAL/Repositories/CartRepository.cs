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
        Task ClearAsync(int customerId);                                     // after placing an order / deleting account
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
    }
}
