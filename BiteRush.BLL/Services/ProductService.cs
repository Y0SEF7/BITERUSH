using BiteRush.BLL.DTOs;
using BiteRush.DAL.Entities;
using BiteRush.DAL.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BiteRush.BLL.Services
{
    public interface IProductService
    {
        // ---------- Customer pages ----------
        Task<List<ProductDto>> GetMenuAsync(int? categoryId, string? search, string? sort);   // sort: popular / price-low / price-high
        Task<List<ProductDto>> GetBestSellersAsync(int count, int? categoryId);    // Home page

        // ---------- Admin pages ----------
        Task<ProductsPageDto> GetAdminPageAsync(int? categoryId, string? search, int page, int pageSize);   // search + filter + paging in SQL
        Task<ProductFormDto?> GetForEditAsync(int id);
        Task<string?> AddAsync(ProductFormDto dto);                                 // null = success, otherwise the error message
        Task<string?> UpdateAsync(ProductFormDto dto);
        Task<string?> SetAvailabilityAsync(int id, bool isAvailable);
        Task<string?> DeleteAsync(int id);
        Task<bool> IsImageUsedAsync(string imagePath);                             // is the picture file still used by a product?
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
            var products = await _products.GetAllWithCategoryAsync(categoryId, search?.Trim());   // filter + search in SQL
            var sold = await _products.GetSoldQuantitiesAsync();                                  // ProductId -> quantity sold

            var list = products.Select(p => ToDto(p, sold.GetValueOrDefault(p.ProductId))).ToList();

            if (sort == "price-low")
                return list.OrderBy(p => p.Price).ToList();

            if (sort == "price-high")
                return list.OrderByDescending(p => p.Price).ToList();

            // "Most popular" (default)
            return list.OrderByDescending(p => p.Sold).ThenBy(p => p.Id).ToList();
        }

        public async Task<List<ProductDto>> GetBestSellersAsync(int count, int? categoryId)
        {
            var products = await _products.GetBestSellersAsync(count, categoryId);
            var sold = await _products.GetSoldQuantitiesAsync();
            return products.Select(p => ToDto(p, sold.GetValueOrDefault(p.ProductId))).ToList();
        }

        // ---------- Admin pages ----------

        public async Task<ProductsPageDto> GetAdminPageAsync(int? categoryId, string? search, int page, int pageSize)
        {
            search = search?.Trim();

            int total = await _products.CountAsync(categoryId, search);
            page = PagedResult<ProductDto>.ClampPage(page, total, pageSize, out int totalPages);

            var products = await _products.GetPageAsync(categoryId, search, (page - 1) * pageSize, pageSize);
            var countByCategory = await _products.CountByCategoryAsync(search);

            return new ProductsPageDto
            {
                Items = products.Select(p => ToDto(p, 0)).ToList(),
                TotalCount = total,
                Page = page,
                TotalPages = totalPages,
                CountByCategory = countByCategory,
                AllCount = countByCategory.Values.Sum()
            };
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
            return await SaveAsync("The product couldn't be saved. Please try again.");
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
            return await SaveAsync("The product couldn't be saved. Please try again.");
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
            return await SaveAsync("The product couldn't be deleted. It may be used in an order.");
        }

        public Task<bool> IsImageUsedAsync(string imagePath)
        {
            return _products.IsImageUsedAsync(imagePath);
        }

        // SaveChanges -> null, or a message if the database refused the change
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

        // Entity -> DTO   (sold = quantity sold, used by "Most popular")
        private static ProductDto ToDto(Product p, int sold)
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
                Sold = sold
            };
        }
    }
}
