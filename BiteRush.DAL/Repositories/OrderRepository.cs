using BiteRush.DAL.Context;
using BiteRush.DAL.Entities;
using BiteRush.DAL.Enums;
using Microsoft.EntityFrameworkCore;

namespace BiteRush.DAL.Repositories
{
    public interface IOrderRepository : IGenericRepository<Order>
    {
        // ---------- Read only (AsNoTracking) ----------
        Task<Order?> GetWithDetailsAsync(int orderId);                       // items + products + customer + invoice
        Task<List<Order>> GetByCustomerAsync(int customerId);                // "My Orders"

        // ---------- Admin Orders + Invoices pages (search + filter + paging run in SQL) ----------
        Task<List<Order>> GetPageAsync(OrderStatus? status, string? search, int skip, int take);
        Task<int> CountAsync(OrderStatus? status, string? search);
        Task<Dictionary<OrderStatus, int>> CountByStatusAsync();             // the numbers on the filter buttons
        Task<decimal> SumTotalAsync(bool delivered, string? search);         // items + fees of delivered (paid) or of active (unpaid) orders

        // ---------- Dashboard ----------
        Task<int> CountByStatusAsync(OrderStatus status);
        Task<int> CountBetweenAsync(DateTime from, DateTime to);             // orders placed in [from, to)
        Task<List<DateTime>> GetOrderDatesSinceAsync(DateTime from);         // the chart (only the dates are loaded)
        Task<decimal> SumDeliveredSinceAsync(DateTime from);                 // cash collected (by DeliveredAt)
        Task<List<Order>> GetRecentAsync(int count);                         // the last orders only

        Task<bool> HasActiveOrdersAsync(int customerId);                     // block account delete if true
    }

    public class OrderRepository : GenericRepository<Order>, IOrderRepository
    {
        public OrderRepository(BiteRushDbContext context) : base(context) { }

        private IQueryable<Order> WithDetails =>
            _set.AsNoTracking()
                .Include(o => o.Customer)
                .Include(o => o.Invoice)
                .Include(o => o.OrderItems).ThenInclude(oi => oi.Product);

        // Status filter + search (order / invoice number, customer name or phone, product name) -> SQL WHERE
        private IQueryable<Order> Filter(IQueryable<Order> query, OrderStatus? status, string? search)
        {
            if (status.HasValue)
                query = query.Where(o => o.Status == status.Value);

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                // "ORD-1024", "#1024" or "INV-1024" -> 1024
                string digits = new string(search.Where(char.IsDigit).ToArray());
                int orderId = digits.Length > 0 && digits.Length < 10 ? int.Parse(digits) : -1;

                query = query.Where(o => o.OrderId == orderId
                                      || o.DeliveryName.Contains(search)
                                      || o.DeliveryPhone.Contains(search)
                                      || o.Customer.FullName.Contains(search)
                                      || o.OrderItems.Any(oi => oi.Product.NameEn.Contains(search) || oi.Product.NameAr.Contains(search)));
            }

            return query;
        }

        public Task<Order?> GetWithDetailsAsync(int orderId) =>
            WithDetails.FirstOrDefaultAsync(o => o.OrderId == orderId);

        public Task<List<Order>> GetByCustomerAsync(int customerId) =>
            WithDetails.Where(o => o.CustomerId == customerId)
                       .OrderByDescending(o => o.OrderDate)
                       .ToListAsync();

        public Task<List<Order>> GetPageAsync(OrderStatus? status, string? search, int skip, int take) =>
            Filter(WithDetails, status, search)
                .OrderByDescending(o => o.OrderDate)
                .ThenByDescending(o => o.OrderId)
                .Skip(skip)
                .Take(take)
                .ToListAsync();

        public Task<int> CountAsync(OrderStatus? status, string? search) =>
            Filter(_set, status, search).CountAsync();

        public Task<Dictionary<OrderStatus, int>> CountByStatusAsync() =>
            _set.GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Status, x => x.Count);

        public async Task<decimal> SumTotalAsync(bool delivered, string? search)
        {
            var orders = Filter(_set, null, search);
            orders = delivered
                ? orders.Where(o => o.Status == OrderStatus.Delivered)
                : orders.Where(o => o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled);

            decimal items = await orders.SelectMany(o => o.OrderItems).SumAsync(oi => (decimal?)(oi.Quantity * oi.UnitPrice)) ?? 0;
            decimal fees = await orders.SumAsync(o => (decimal?)o.DeliveryFee) ?? 0;
            return items + fees;
        }

        public Task<int> CountByStatusAsync(OrderStatus status) =>
            _set.CountAsync(o => o.Status == status);

        public Task<int> CountBetweenAsync(DateTime from, DateTime to) =>
            _set.CountAsync(o => o.OrderDate >= from && o.OrderDate < to);

        public Task<List<DateTime>> GetOrderDatesSinceAsync(DateTime from) =>
            _set.Where(o => o.OrderDate >= from).Select(o => o.OrderDate).ToListAsync();

        // The cash is collected when the order is delivered -> use DeliveredAt, not OrderDate
        public async Task<decimal> SumDeliveredSinceAsync(DateTime from)
        {
            var delivered = _set.Where(o => o.Status == OrderStatus.Delivered && o.DeliveredAt >= from);

            decimal items = await delivered.SelectMany(o => o.OrderItems).SumAsync(oi => (decimal?)(oi.Quantity * oi.UnitPrice)) ?? 0;
            decimal fees = await delivered.SumAsync(o => (decimal?)o.DeliveryFee) ?? 0;
            return items + fees;
        }

        public Task<List<Order>> GetRecentAsync(int count) =>
            _set.AsNoTracking()
                .Include(o => o.Customer)
                .Include(o => o.OrderItems)
                .OrderByDescending(o => o.OrderDate)
                .ThenByDescending(o => o.OrderId)
                .Take(count)
                .ToListAsync();

        public Task<bool> HasActiveOrdersAsync(int customerId) =>
            _set.AnyAsync(o => o.CustomerId == customerId
                            && (o.Status == OrderStatus.Pending
                             || o.Status == OrderStatus.Preparing
                             || o.Status == OrderStatus.OutForDelivery));
    }
}
