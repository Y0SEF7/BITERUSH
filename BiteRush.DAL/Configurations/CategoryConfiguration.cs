using BiteRush.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BiteRush.DAL.Configurations
{
    public class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            builder.ToTable("Categories");
            builder.HasKey(c => c.CategoryId);

            builder.Property(c => c.NameEn).IsRequired().HasMaxLength(50);
            builder.Property(c => c.NameAr).IsRequired().HasMaxLength(50);

            builder.HasIndex(c => c.NameEn).IsUnique();
            builder.HasIndex(c => c.NameAr).IsUnique();
        }
    }
}
