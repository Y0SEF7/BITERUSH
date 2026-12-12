using BiteRush.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BiteRush.DAL.Configurations
{
    public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
    {
        public void Configure(EntityTypeBuilder<CartItem> builder)
        {
            builder.ToTable("CartItems", t =>
                t.HasCheckConstraint("CK_CartItems_Quantity", "[Quantity] > 0"));

            // Composite PK -> the same product can't be added twice (quantity increases instead)
            builder.HasKey(ci => new { ci.CustomerId, ci.ProductId });

            builder.Property(ci => ci.AddedAt).HasDefaultValueSql("GETDATE()");

            builder.HasOne(ci => ci.Customer)
                   .WithMany(c => c.CartItems)
                   .HasForeignKey(ci => ci.CustomerId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(ci => ci.Product)
                   .WithMany(p => p.CartItems)
                   .HasForeignKey(ci => ci.ProductId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
