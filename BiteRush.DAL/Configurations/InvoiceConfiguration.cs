using BiteRush.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BiteRush.DAL.Configurations
{
    public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
    {
        public void Configure(EntityTypeBuilder<Invoice> builder)
        {
            builder.ToTable("Invoices");
            builder.HasKey(i => i.InvoiceId);

            builder.Property(i => i.InvoiceNumber).IsRequired().HasMaxLength(20);
            builder.HasIndex(i => i.InvoiceNumber).IsUnique();

            builder.Property(i => i.IssueDate).HasDefaultValueSql("GETDATE()");

            // HAS (1:1) - FK on Invoice side, EF creates a UNIQUE index on OrderId automatically
            builder.HasOne(i => i.Order)
                   .WithOne(o => o.Invoice)
                   .HasForeignKey<Invoice>(i => i.OrderId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
