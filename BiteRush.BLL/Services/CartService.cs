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
        Task ChangeQuantityAsync(int customerId, int productId, int change); // +1 / -1  (0 left -> removed)
        Task RemoveAsync(int customerId, int productId);
        Task ClearAsync(int customerId);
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

            // Already in the cart -> quantity + 1
            var item = await _cart.GetItemAsync(customerId, productId);
            if (item != null)
            {
                item.Quantity++;
                _cart.Update(item);
            }
            else
            {
                await _cart.AddAsync(new CartItem
                {
                    CustomerId = customerId,
                    ProductId = productId,
                    Quantity = 1,
                    AddedAt = DateTime.Now
                });
            }

            return await SaveAsync();
        }

        public async Task ChangeQuantityAsync(int customerId, int productId, int change)
        {
            if (!await _customers.IsActiveAsync(customerId))
                return;

            var item = await _cart.GetItemAsync(customerId, productId);
            if (item == null)
                return;

            item.Quantity += change;

            if (item.Quantity <= 0)
                _cart.Remove(item);       // 0 left -> remove it from the cart
            else
                _cart.Update(item);

            await SaveAsync();
        }

        public async Task RemoveAsync(int customerId, int productId)
        {
            var item = await _cart.GetItemAsync(customerId, productId);
            if (item == null)
                return;

            _cart.Remove(item);
            await SaveAsync();
        }

        public async Task ClearAsync(int customerId)
        {
            await _cart.ClearAsync(customerId);
            await SaveAsync();
        }

        // SaveChanges -> null, or a message if the database refused the change.
        // Example: the customer clicks "Add" twice very fast -> both clicks try to add the same row,
        // the second one is refused (composite PK). The cart is still correct, so we only show a message.
        private async Task<string?> SaveAsync()
        {
            try
            {
                await _unitOfWork.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateException)
            {
                return "Your cart couldn't be updated. Please try again.";
            }
        }
    }
}
