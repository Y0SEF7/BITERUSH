using BiteRush.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BiteRush.DAL.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("Products", t =>
                t.HasCheckConstraint("CK_Products_Price", "[Price] > 0"));

            builder.HasKey(p => p.ProductId);

            builder.Property(p => p.NameEn).IsRequired().HasMaxLength(100);
            builder.Property(p => p.NameAr).IsRequired().HasMaxLength(100);
            builder.Property(p => p.DescriptionEn).HasMaxLength(500);
            builder.Property(p => p.DescriptionAr).HasMaxLength(500);
            builder.Property(p => p.Price).HasPrecision(10, 2);
            builder.Property(p => p.ImagePath).HasMaxLength(255);
            builder.Property(p => p.IsAvailable).IsRequired();

            // BELONGS TO (1:N) - a category that has products cannot be deleted
            builder.HasOne(p => p.Category)
                   .WithMany(c => c.Products)
                   .HasForeignKey(p => p.CategoryId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
