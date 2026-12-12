using System.Globalization;
using BiteRush.BLL.DTOs;
using BiteRush.DAL.Entities;
using BiteRush.DAL.Enums;
using BiteRush.DAL.Repositories;

namespace BiteRush.BLL.Services
{
    public interface IDashboardService
    {
        Task<DashboardDto> GetAsync();
        Task<int> GetPendingCountAsync();      // the yellow number next to "Orders" in the sidebar
    }

    public class DashboardService : IDashboardService
    {
        private readonly IOrderRepository _orders;
        private readonly ICustomerRepository _customers;
        private readonly IProductRepository _products;

        public DashboardService(IOrderRepository orders, ICustomerRepository customers, IProductRepository products)
        {
            _orders = orders;
            _customers = customers;
            _products = products;
        }

        public async Task<DashboardDto> GetAsync()
        {
            DateTime today = DateTime.Today;
            DateTime weekStart = today.AddDays(-6);          // "this week" = the last 7 days

            // Orders of the last 8 days (7 days + yesterday of the first day)
            var orders = await _orders.GetSinceAsync(today.AddDays(-7));

            var dto = new DashboardDto
            {
                OrdersToday = orders.Count(o => o.OrderDate.Date == today),
                OrdersYesterday = orders.Count(o => o.OrderDate.Date == today.AddDays(-1)),
                CashThisWeek = orders
                    .Where(o => o.OrderDate >= weekStart && o.Status == OrderStatus.Delivered)
                    .Sum(o => OrderTotal(o)),
                PendingOrders = await _orders.CountByStatusAsync(OrderStatus.Pending),
                Customers = await _customers.CountActiveCustomersAsync(),
                OrdersThisWeek = orders.Count(o => o.OrderDate >= weekStart)
            };

            var customers = await _customers.GetActiveCustomersAsync();
            dto.NewCustomersThisWeek = customers.Count(c => c.CreatedAt >= weekStart);

            // Chart: one bar per day
            for (int i = 0; i < 7; i++)
            {
                DateTime day = weekStart.AddDays(i);
                dto.Week.Add(new DayOrdersDto
                {
                    Day = day.ToString("ddd", CultureInfo.InvariantCulture),
                    Count = orders.Count(o => o.OrderDate.Date == day)
                });
            }

            // Top 4 products by quantity sold
            var best = await _products.GetBestSellersAsync(4);
            dto.TopSellers = best
                .Select(p => new TopSellerDto { Name = p.NameEn, ImagePath = p.ImagePath, Sold = p.OrderItems.Sum(oi => oi.Quantity) })
                .Where(t => t.Sold > 0)
                .ToList();

            // Last 5 orders
            var recent = await _orders.GetAllWithDetailsAsync();
            dto.RecentOrders = recent
                .Take(5)
                .Select(o => new RecentOrderDto
                {
                    Id = o.OrderId,
                    CustomerName = o.Customer.FullName,
                    Items = o.OrderItems.Sum(oi => oi.Quantity),
                    Total = OrderTotal(o),
                    Status = o.Status.ToString(),
                    OrderDate = o.OrderDate
                })
                .ToList();

            return dto;
        }

        public async Task<int> GetPendingCountAsync()
        {
            return await _orders.CountByStatusAsync(OrderStatus.Pending);
        }

        // Order total = items + delivery fee
        private static decimal OrderTotal(Order o)
        {
            return o.OrderItems.Sum(oi => oi.Quantity * oi.UnitPrice) + o.DeliveryFee;
        }
    }
}
