using BiteRush.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BiteRush.DAL.Configurations
{
    public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
    {
        public void Configure(EntityTypeBuilder<Customer> builder)
        {
            builder.ToTable("Customers", t =>
            {
                // Soft delete: DeletedAt is filled only when IsDeleted = 1
                t.HasCheckConstraint("CK_Customers_SoftDelete",
                    "([IsDeleted] = 0 AND [DeletedAt] IS NULL) OR ([IsDeleted] = 1 AND [DeletedAt] IS NOT NULL)");
            });

            builder.HasKey(c => c.CustomerId);

            builder.Property(c => c.FullName).IsRequired().HasMaxLength(100);
            builder.Property(c => c.Email).IsRequired().HasMaxLength(100);
            builder.Property(c => c.Phone).IsRequired().HasMaxLength(20);     // for delivery, not for login
            builder.Property(c => c.Street).IsRequired().HasMaxLength(150);
            builder.Property(c => c.Area).IsRequired().HasMaxLength(100);
            builder.Property(c => c.BuildingDetails).HasMaxLength(100);
            builder.Property(c => c.PasswordHash).IsRequired().HasMaxLength(255);
            builder.Property(c => c.CreatedAt).HasDefaultValueSql("GETDATE()");
            builder.Property(c => c.IsDeleted)
                   .IsRequired()
                   .HasDefaultValue(false);

            // Email is unique only among active accounts,
            // so a customer who deleted the account can register again with the same email.
            builder.HasIndex(c => c.Email)
                   .IsUnique()
                   .HasFilter("[IsDeleted] = 0");
        }
    }
}
