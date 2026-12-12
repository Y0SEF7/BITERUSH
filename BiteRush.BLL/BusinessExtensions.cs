using BiteRush.BLL.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BiteRush.BLL
{
    public static class BusinessExtensions
    {
        // Registers all BLL services (called from Program.cs)
        public static IServiceCollection AddBusiness(this IServiceCollection services)
        {
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<IProductService, ProductService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<ICartService, CartService>();
            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<ICustomerService, CustomerService>();

            return services;
        }
    }
}
