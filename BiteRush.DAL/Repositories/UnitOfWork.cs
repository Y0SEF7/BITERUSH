using BiteRush.DAL.Context;
using Microsoft.EntityFrameworkCore.Storage;

namespace BiteRush.DAL.Repositories
{
    // One SaveChanges for everything the BLL did -> one database transaction.
    // BeginTransactionAsync is for flows that need more than one SaveChanges
    // (e.g. Place Order: save the order to get OrderId, then create INV-<OrderId>).
    public interface IUnitOfWork
    {
        Task<int> SaveChangesAsync();
        Task<IDbContextTransaction> BeginTransactionAsync();
    }

    public class UnitOfWork : IUnitOfWork
    {
        private readonly BiteRushDbContext _context;

        public UnitOfWork(BiteRushDbContext context) => _context = context;

        public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();

        public Task<IDbContextTransaction> BeginTransactionAsync() => _context.Database.BeginTransactionAsync();
    }
}
