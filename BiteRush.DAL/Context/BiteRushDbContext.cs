using BiteRush.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace BiteRush.DAL.Context
{
    public class BiteRushDbContext : DbContext
    {
        public BiteRushDbContext(
            DbContextOptions<BiteRushDbContext> options)
            : base(options)
        {
        }

        public DbSet<Admin> Admins => Set<Admin>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<CartItem> CartItems => Set<CartItem>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<Invoice> Invoices => Set<Invoice>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Applies every IEntityTypeConfiguration in the Configurations folder
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(BiteRushDbContext).Assembly);
        }
    }
}
