using System.Data.Common;
using BiteRush.BLL.DTOs;
using BiteRush.DAL.Entities;
using BiteRush.DAL.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BiteRush.BLL.Services
{
    public interface ICartService
    {
        Task<CartDto> GetCartAsync(int customerId);
        Task<Dictionary<int, int>> GetQuantitiesAsync(int customerId);     // ProductId -> Quantity (Menu page steppers)
        Task<int> CountAsync(int customerId);                               // the number on the cart icon
        Task<string?> AddAsync(int customerId, int productId);              // null = success, otherwise the error message
        Task<string?> ChangeQuantityAsync(int customerId, int productId, int change); // +1 / -1  (0 left -> removed)
        Task<string?> RemoveAsync(int customerId, int productId);
        Task<string?> ClearAsync(int customerId);
    }

    public class CartService : ICartService
    {
        // Same delivery fee for every order
        public const decimal DeliveryFee = 25m;

        private readonly ICartRepository _cart;
        private readonly IProductRepository _products;
        private readonly ICustomerRepository _customers;
        private readonly IUnitOfWork _unitOfWork;

        public CartService(ICartRepository cart, IProductRepository products, ICustomerRepository customers, IUnitOfWork unitOfWork)
        {
            _cart = cart;
            _products = products;
            _customers = customers;
            _unitOfWork = unitOfWork;
        }

        public async Task<CartDto> GetCartAsync(int customerId)
        {
            var items = await _cart.GetCustomerCartAsync(customerId);

            var dto = new CartDto
            {
                Items = items.Select(ci => new CartItemDto
                {
                    ProductId = ci.ProductId,
                    NameEn = ci.Product.NameEn,
                    NameAr = ci.Product.NameAr,
                    DescriptionEn = ci.Product.DescriptionEn,
                    DescriptionAr = ci.Product.DescriptionAr,
                    ImagePath = ci.Product.ImagePath,
                    UnitPrice = ci.Product.Price,
                    Quantity = ci.Quantity,
                    LineTotal = ci.Product.Price * ci.Quantity,
                    IsAvailable = ci.Product.IsAvailable
                }).ToList()
            };

            dto.Count = dto.Items.Sum(i => i.Quantity);
            dto.Subtotal = dto.Items.Sum(i => i.LineTotal);
            dto.DeliveryFee = dto.Items.Count > 0 ? DeliveryFee : 0;
            dto.Total = dto.Subtotal + dto.DeliveryFee;
            return dto;
        }

        public async Task<Dictionary<int, int>> GetQuantitiesAsync(int customerId)
        {
            var items = await _cart.GetCustomerCartAsync(customerId);
            return items.ToDictionary(ci => ci.ProductId, ci => ci.Quantity);
        }

        public Task<int> CountAsync(int customerId)
        {
            return _cart.CountItemsAsync(customerId);
        }

        public async Task<string?> AddAsync(int customerId, int productId)
        {
            // A deleted account can't use the cart
            if (!await _customers.IsActiveAsync(customerId))
                return "Your account is not active.";

            var product = await _products.GetByIdAsync(productId);
            if (product == null)
                return "Product not found.";

            if (!product.IsAvailable)
                return "This product is not available right now.";

            try
            {
                // 1) Already in the cart -> Quantity + 1 (one SQL statement, so two fast clicks give + 2)
                if (await _cart.IncreaseQuantityAsync(customerId, productId) > 0)
                    return null;

                // 2) Not in the cart yet -> add the row
                await _cart.AddAsync(new CartItem
                {
                    CustomerId = customerId,
                    ProductId = productId,
                    Quantity = 1,
                    AddedAt = DateTime.Now
                });
                await _unitOfWork.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateException)
            {
                // Another click added the same row at the same moment (the composite PK refused ours)
                // -> the row is there now, so this click is a + 1 on it
                try
                {
                    if (await _cart.IncreaseQuantityAsync(customerId, productId) > 0)
                        return null;
                }
                catch (DbException)
                {
                }
                return CartError;
            }
            catch (DbException)
            {
                return CartError;
            }
        }

        // change > 0 -> the same as "Add" (+1), change < 0 -> -1 (the last piece -> removed)
        public async Task<string?> ChangeQuantityAsync(int customerId, int productId, int change)
        {
            if (change > 0)
                return await AddAsync(customerId, productId);

            if (!await _customers.IsActiveAsync(customerId))
                return "Your account is not active.";

            try
            {
                // Tried again only if another click changed the same row between our two SQL statements
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    // More than 1 -> Quantity - 1
                    if (await _cart.DecreaseQuantityAsync(customerId, productId) > 0)
                        return null;

                    // Exactly 1 -> remove the row (only if it is still 1)
                    if (await _cart.DeleteItemAsync(customerId, productId, onlyIfQuantity: 1) > 0)
                        return null;

                    // Not in the cart anymore -> nothing to do
                    if (await _cart.GetItemAsync(customerId, productId) == null)
                        return null;
                }

                return CartError;
            }
            catch (DbException)
            {
                return CartError;
            }
        }

        public async Task<string?> RemoveAsync(int customerId, int productId)
        {
            try
            {
                await _cart.DeleteItemAsync(customerId, productId);   // already removed -> 0 rows, that's fine
                return null;
            }
            catch (DbException)
            {
                return CartError;
            }
        }

        public async Task<string?> ClearAsync(int customerId)
        {
            try
            {
                await _cart.DeleteAllAsync(customerId);
                return null;
            }
            catch (DbException)
            {
                return CartError;
            }
        }

        // The message when the database refused the change
        private const string CartError = "Your cart couldn't be updated. Please try again.";
    }
}
