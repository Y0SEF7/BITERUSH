using BiteRush.DAL.Context;
using BiteRush.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace BiteRush.DAL.Repositories
{
    public interface IInvoiceRepository : IGenericRepository<Invoice>
    {
        Task<Invoice?> GetByOrderIdAsync(int orderId);
        Task<bool> NumberExistsAsync(string invoiceNumber);
    }

    public class InvoiceRepository : GenericRepository<Invoice>, IInvoiceRepository
    {
        public InvoiceRepository(BiteRushDbContext context) : base(context) { }

        public Task<Invoice?> GetByOrderIdAsync(int orderId) =>
            _set.FirstOrDefaultAsync(i => i.OrderId == orderId);

        public Task<bool> NumberExistsAsync(string invoiceNumber) =>
            _set.AnyAsync(i => i.InvoiceNumber == invoiceNumber);
    }
}
