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

        // Every number is counted / summed in SQL; only small results come back
        public async Task<DashboardDto> GetAsync()
        {
            DateTime today = DateTime.Today;
            DateTime tomorrow = today.AddDays(1);
            DateTime weekStart = today.AddDays(-6);          // "this week" = the last 7 days (today included)

            var dto = new DashboardDto
            {
                OrdersToday = await _orders.CountBetweenAsync(today, tomorrow),
                OrdersYesterday = await _orders.CountBetweenAsync(today.AddDays(-1), today),
                OrdersThisWeek = await _orders.CountBetweenAsync(weekStart, tomorrow),

                // Cash is collected on delivery -> counted by DeliveredAt (not by OrderDate)
                CashThisWeek = await _orders.SumDeliveredSinceAsync(weekStart),

                PendingOrders = await _orders.CountByStatusAsync(OrderStatus.Pending),
                Customers = await _customers.CountActiveCustomersAsync(),
                NewCustomersThisWeek = await _customers.CountCreatedSinceAsync(weekStart)
            };

            // Chart: one bar per day (only the order dates are loaded)
            var dates = await _orders.GetOrderDatesSinceAsync(weekStart);
            for (int i = 0; i < 7; i++)
            {
                DateTime day = weekStart.AddDays(i);
                dto.Week.Add(new DayOrdersDto
                {
                    Day = day.ToString("ddd", CultureInfo.InvariantCulture),
                    Count = dates.Count(d => d.Date == day)
                });
            }

            // Top 4 products by quantity sold (cancelled orders are not counted)
            var best = await _products.GetBestSellersAsync(4);
            var sold = await _products.GetSoldQuantitiesAsync();
            dto.TopSellers = best
                .Select(p => new TopSellerDto { Name = p.NameEn, NameAr = p.NameAr, ImagePath = p.ImagePath, Sold = sold.GetValueOrDefault(p.ProductId) })
                .Where(t => t.Sold > 0)
                .ToList();

            // Last 5 orders only
            var recent = await _orders.GetRecentAsync(5);
            dto.RecentOrders = recent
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
