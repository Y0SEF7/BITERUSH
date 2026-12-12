using BiteRush.BLL.DTOs;
using BiteRush.DAL.Entities;
using BiteRush.DAL.Repositories;

namespace BiteRush.BLL.Services
{
    public interface IProductService
    {
        // ---------- Customer pages ----------
        Task<List<ProductDto>> GetMenuAsync(int? categoryId, string? search, string? sort);   // sort: popular / price-low / price-high
        Task<List<ProductDto>> GetBestSellersAsync(int count, int? categoryId);    // Home page

        // ---------- Admin pages ----------
        Task<List<ProductDto>> GetAdminListAsync(string? search);                   // all products (available or not)
        Task<ProductFormDto?> GetForEditAsync(int id);
        Task<string?> AddAsync(ProductFormDto dto);                                 // null = success, otherwise the error message
        Task<string?> UpdateAsync(ProductFormDto dto);
        Task<string?> SetAvailabilityAsync(int id, bool isAvailable);
        Task<string?> DeleteAsync(int id);
    }

    public class ProductService : IProductService
    {
        private readonly IProductRepository _products;
        private readonly ICategoryRepository _categories;
        private readonly IUnitOfWork _unitOfWork;

        public ProductService(IProductRepository products, ICategoryRepository categories, IUnitOfWork unitOfWork)
        {
            _products = products;
            _categories = categories;
            _unitOfWork = unitOfWork;
        }

        // ---------- Customer pages ----------

        // All products (unavailable ones are shown greyed out with "Currently unavailable")
        public async Task<List<ProductDto>> GetMenuAsync(int? categoryId, string? search, string? sort)
        {
            // The best-sellers query already sorts by "most popular" and loads the sold quantity
            var products = (await _products.GetBestSellersAsync(int.MaxValue, categoryId)).Select(ToDto).ToList();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                products = products
                    .Where(p => p.NameEn.Contains(search, StringComparison.OrdinalIgnoreCase)
                             || p.NameAr.Contains(search)
                             || p.CategoryNameEn.Contains(search, StringComparison.OrdinalIgnoreCase)
                             || p.CategoryNameAr.Contains(search))
                    .ToList();
            }

            if (sort == "price-low")
                products = products.OrderBy(p => p.Price).ToList();
            else if (sort == "price-high")
                products = products.OrderByDescending(p => p.Price).ToList();

            return products;
        }

        public async Task<List<ProductDto>> GetBestSellersAsync(int count, int? categoryId)
        {
            var products = await _products.GetBestSellersAsync(count, categoryId);
            return products.Select(ToDto).ToList();
        }

        // ---------- Admin pages ----------

        public async Task<List<ProductDto>> GetAdminListAsync(string? search)
        {
            var products = await _products.GetAllWithCategoryAsync(null, search?.Trim(), onlyAvailable: false);
            return products.Select(ToDto).ToList();
        }

        public async Task<ProductFormDto?> GetForEditAsync(int id)
        {
            var p = await _products.GetByIdAsync(id);
            if (p == null)
                return null;

            return new ProductFormDto
            {
                Id = p.ProductId,
                NameEn = p.NameEn,
                NameAr = p.NameAr,
                CategoryId = p.CategoryId,
                Price = p.Price,
                DescriptionEn = p.DescriptionEn,
                DescriptionAr = p.DescriptionAr,
                IsAvailable = p.IsAvailable,
                ImagePath = p.ImagePath
            };
        }

        public async Task<string?> AddAsync(ProductFormDto dto)
        {
            if (await _categories.GetByIdAsync(dto.CategoryId) == null)
                return "Please choose a category.";

            var product = new Product
            {
                NameEn = dto.NameEn.Trim(),
                NameAr = dto.NameAr.Trim(),
                CategoryId = dto.CategoryId,
                Price = dto.Price,
                DescriptionEn = dto.DescriptionEn?.Trim(),
                DescriptionAr = dto.DescriptionAr?.Trim(),
                IsAvailable = dto.IsAvailable,
                ImagePath = dto.ImagePath
            };

            await _products.AddAsync(product);
            await _unitOfWork.SaveChangesAsync();
            return null;
        }

        public async Task<string?> UpdateAsync(ProductFormDto dto)
        {
            var product = await _products.GetByIdAsync(dto.Id!.Value);
            if (product == null)
                return "Product not found.";

            if (await _categories.GetByIdAsync(dto.CategoryId) == null)
                return "Please choose a category.";

            product.NameEn = dto.NameEn.Trim();
            product.NameAr = dto.NameAr.Trim();
            product.CategoryId = dto.CategoryId;
            product.Price = dto.Price;
            product.DescriptionEn = dto.DescriptionEn?.Trim();
            product.DescriptionAr = dto.DescriptionAr?.Trim();
            product.IsAvailable = dto.IsAvailable;

            // A new picture was uploaded -> replace it, otherwise keep the old one
            if (dto.ImagePath != null)
                product.ImagePath = dto.ImagePath;

            _products.Update(product);
            await _unitOfWork.SaveChangesAsync();
            return null;
        }

        public async Task<string?> SetAvailabilityAsync(int id, bool isAvailable)
        {
            var product = await _products.GetByIdAsync(id);
            if (product == null)
                return "Product not found.";

            product.IsAvailable = isAvailable;
            _products.Update(product);
            await _unitOfWork.SaveChangesAsync();
            return null;
        }

        public async Task<string?> DeleteAsync(int id)
        {
            var product = await _products.GetByIdAsync(id);
            if (product == null)
                return "Product not found.";

            // A product in old orders can't be deleted (Restrict) -> it should be turned off instead
            if (await _products.IsInAnyOrderAsync(id))
                return "This product is in old orders, so it can't be deleted. Turn off \"Available\" instead.";

            _products.Remove(product);
            await _unitOfWork.SaveChangesAsync();
            return null;
        }

        // Entity -> DTO
        private static ProductDto ToDto(Product p)
        {
            return new ProductDto
            {
                Id = p.ProductId,
                CategoryId = p.CategoryId,
                CategoryNameEn = p.Category.NameEn,
                CategoryNameAr = p.Category.NameAr,
                NameEn = p.NameEn,
                NameAr = p.NameAr,
                DescriptionEn = p.DescriptionEn,
                DescriptionAr = p.DescriptionAr,
                Price = p.Price,
                ImagePath = p.ImagePath,
                IsAvailable = p.IsAvailable,
                Sold = p.OrderItems.Sum(oi => oi.Quantity)       // 0 if the order items were not loaded
            };
        }
    }
}
