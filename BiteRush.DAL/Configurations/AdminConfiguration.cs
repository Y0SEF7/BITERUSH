using BiteRush.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BiteRush.DAL.Configurations
{
    public class AdminConfiguration : IEntityTypeConfiguration<Admin>
    {
        public void Configure(EntityTypeBuilder<Admin> builder)
        {
            builder.ToTable("Admins");

            builder.HasKey(a => a.AdminId);

            builder.Property(a => a.FullName).IsRequired().HasMaxLength(100);
            builder.Property(a => a.Email).IsRequired().HasMaxLength(100);
            builder.Property(a => a.PasswordHash).IsRequired().HasMaxLength(255);

            // No two admins with the same email
            builder.HasIndex(a => a.Email).IsUnique();
        }
    }
}
