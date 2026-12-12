using BiteRush.DAL.Context;
using BiteRush.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace BiteRush.DAL.Repositories
{
    public interface IAdminRepository : IGenericRepository<Admin>
    {
        Task<Admin?> GetByEmailAsync(string email);     // used by Login
        Task<bool> AnyAdminAsync();                     // used by the admin seeder
    }

    public class AdminRepository : GenericRepository<Admin>, IAdminRepository
    {
        public AdminRepository(BiteRushDbContext context) : base(context) { }

        public async Task<Admin?> GetByEmailAsync(string email)
        {
            return await _set.FirstOrDefaultAsync(a => a.Email == email);
        }

        public async Task<bool> AnyAdminAsync()
        {
            return await _set.AnyAsync();
        }
    }
}
