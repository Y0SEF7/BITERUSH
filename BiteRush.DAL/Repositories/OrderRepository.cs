using BiteRush.DAL.Context;
using BiteRush.DAL.Entities;
using BiteRush.DAL.Enums;
using Microsoft.EntityFrameworkCore;

namespace BiteRush.DAL.Repositories
{
    public interface IOrderRepository : IGenericRepository<Order>
    {
        Task<Order?> GetWithDetailsAsync(int orderId);                   // items + products + customer + invoice
        Task<List<Order>> GetByCustomerAsync(int customerId);                    // "My Orders"
        Task<List<Order>> GetAllWithDetailsAsync(OrderStatus? status = null);   // admin Orders page
        Task<bool> HasActiveOrdersAsync(int customerId);                     // block account delete if true
        Task<int> CountByStatusAsync(OrderStatus status);
        Task<List<Order>> GetSinceAsync(DateTime from);                  // dashboard (today / this week)
    }

    public class OrderRepository : GenericRepository<Order>, IOrderRepository
    {
        public OrderRepository(BiteRushDbContext context) : base(context) { }

        private IQueryable<Order> WithDetails =>
            _set.Include(o => o.Customer)
                .Include(o => o.Invoice)
                .Include(o => o.OrderItems).ThenInclude(oi => oi.Product);

        public Task<Order?> GetWithDetailsAsync(int orderId) =>
            WithDetails.FirstOrDefaultAsync(o => o.OrderId == orderId);

        public Task<List<Order>> GetByCustomerAsync(int customerId) =>
            WithDetails.Where(o => o.CustomerId == customerId)
                       .OrderByDescending(o => o.OrderDate)
                       .ToListAsync();

        public Task<List<Order>> GetAllWithDetailsAsync(OrderStatus? status = null)
        {
            var query = WithDetails;
            if (status.HasValue)
                query = query.Where(o => o.Status == status.Value);

            return query.OrderByDescending(o => o.OrderDate).ToListAsync();
        }

        public Task<bool> HasActiveOrdersAsync(int customerId) =>
            _set.AnyAsync(o => o.CustomerId == customerId
                            && (o.Status == OrderStatus.Pending
                             || o.Status == OrderStatus.Preparing
                             || o.Status == OrderStatus.OutForDelivery));

        public Task<int> CountByStatusAsync(OrderStatus status) =>
            _set.CountAsync(o => o.Status == status);

        public Task<List<Order>> GetSinceAsync(DateTime from) =>
            _set.Include(o => o.OrderItems)
                .Where(o => o.OrderDate >= from)
                .ToListAsync();
    }
}
