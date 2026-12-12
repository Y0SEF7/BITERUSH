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
        Task<List<Customer>> GetActiveCustomersAsync();          // admin Customers page
        Task<int> CountActiveCustomersAsync();                   // dashboard
        Task<List<Customer>> GetActiveWithOrdersAsync();         // admin Customers page (orders count, total spent)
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

        public async Task<List<Customer>> GetActiveCustomersAsync()
        {
            return await _set.Where(c => !c.IsDeleted)
                             .OrderByDescending(c => c.CreatedAt)
                             .ToListAsync();
        }

        public async Task<List<Customer>> GetActiveWithOrdersAsync()
        {
            return await _set.Include(c => c.Orders).ThenInclude(o => o.OrderItems)
                             .Where(c => !c.IsDeleted)
                             .OrderByDescending(c => c.CreatedAt)
                             .ToListAsync();
        }

        public async Task<int> CountActiveCustomersAsync()
        {
            return await _set.CountAsync(c => !c.IsDeleted);
        }
    }
}
