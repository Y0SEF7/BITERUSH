using BiteRush.DAL.Context;
using BiteRush.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace BiteRush.DAL.Repositories
{
    public interface ICustomerRepository : IGenericRepository<Customer>
    {
        Task<Customer?> GetActiveByIdAsync(int customerId);
        Task<Customer?> GetActiveByEmailAsync(string email);     // used by Login
        Task<bool> EmailExistsAsync(string email);               // used by Register
        Task<bool> IsActiveAsync(int customerId);                // the account exists and is not deleted
        Task<int> CountActiveCustomersAsync();                   // dashboard
        Task<int> CountCreatedSinceAsync(DateTime from);         // dashboard "+3 new"

        // Admin Customers page (search + paging run in SQL; only the page's customers load their orders)
        Task<List<Customer>> GetActivePageAsync(string? search, int skip, int take);
        Task<int> CountActiveAsync(string? search);
    }

    public class CustomerRepository : GenericRepository<Customer>, ICustomerRepository
    {
        public CustomerRepository(BiteRushDbContext context) : base(context) { }

        // Every method below ignores deleted accounts (IsDeleted = true)

        public async Task<Customer?> GetActiveByIdAsync(int customerId)
        {
            return await _set.FirstOrDefaultAsync(c => c.CustomerId == customerId && !c.IsDeleted);
        }

        public async Task<Customer?> GetActiveByEmailAsync(string email)
        {
            return await _set.FirstOrDefaultAsync(c => c.Email == email && !c.IsDeleted);
        }

        public async Task<bool> EmailExistsAsync(string email)
        {
            return await _set.AnyAsync(c => c.Email == email && !c.IsDeleted);
        }

        public Task<bool> IsActiveAsync(int customerId) =>
            _set.AnyAsync(c => c.CustomerId == customerId && !c.IsDeleted);

        // Not deleted + search by name, email or phone -> SQL WHERE
        private IQueryable<Customer> FilterActive(string? search)
        {
            var query = _set.Where(c => !c.IsDeleted);

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(c => c.FullName.Contains(search) || c.Email.Contains(search) || c.Phone.Contains(search));
            }

            return query;
        }

        public Task<List<Customer>> GetActivePageAsync(string? search, int skip, int take) =>
            FilterActive(search)
                .AsNoTracking()
                .Include(c => c.Orders).ThenInclude(o => o.OrderItems)
                .OrderByDescending(c => c.CreatedAt)
                .ThenByDescending(c => c.CustomerId)
                .Skip(skip)
                .Take(take)
                .ToListAsync();

        public Task<int> CountActiveAsync(string? search) =>
            FilterActive(search).CountAsync();

        public Task<int> CountCreatedSinceAsync(DateTime from) =>
            _set.CountAsync(c => !c.IsDeleted && c.CreatedAt >= from);

        public async Task<int> CountActiveCustomersAsync()
        {
            return await _set.CountAsync(c => !c.IsDeleted);
        }
    }
}
