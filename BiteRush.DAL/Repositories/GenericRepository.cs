using BiteRush.DAL.Context;
using Microsoft.EntityFrameworkCore;

namespace BiteRush.DAL.Repositories
{
    // Basic CRUD shared by all repositories.
    // Repositories never call SaveChanges -> the BLL saves through IUnitOfWork.
    public interface IGenericRepository<T> where T : class
    {
        Task<T?> GetByIdAsync(params object[] keyValues);
        Task<List<T>> GetAllAsync();
        Task AddAsync(T entity);
        void Update(T entity);
        void Remove(T entity);
    }

    public class GenericRepository<T> : IGenericRepository<T> where T : class
    {
        protected readonly BiteRushDbContext _context;
        protected readonly DbSet<T> _set;

        public GenericRepository(BiteRushDbContext context)
        {
            _context = context;
            _set = context.Set<T>();
        }

        public async Task<T?> GetByIdAsync(params object[] keyValues) => await _set.FindAsync(keyValues);

        public async Task<List<T>> GetAllAsync() => await _set.ToListAsync();

        public async Task AddAsync(T entity) => await _set.AddAsync(entity);

        public void Update(T entity) => _set.Update(entity);

        public void Remove(T entity) => _set.Remove(entity);
    }
}
