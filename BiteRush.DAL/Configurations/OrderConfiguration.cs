using BiteRush.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BiteRush.DAL.Configurations
{
    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.ToTable("Orders", t =>
            {
                t.HasCheckConstraint("CK_Orders_Status",
                    "[Status] IN ('Pending', 'Preparing', 'OutForDelivery', 'Delivered', 'Cancelled')");
                t.HasCheckConstraint("CK_Orders_DeliveryFee", "[DeliveryFee] >= 0");
                // Cash on Delivery: DeliveredAt is filled only when the order is Delivered
                t.HasCheckConstraint("CK_Orders_DeliveredAt",
                    "([Status] = 'Delivered' AND [DeliveredAt] IS NOT NULL) OR ([Status] <> 'Delivered' AND [DeliveredAt] IS NULL)");
            });

            builder.HasKey(o => o.OrderId);

            builder.Property(o => o.OrderDate).HasDefaultValueSql("GETDATE()");

            builder.Property(o => o.Status)
                   .IsRequired()
                   .HasConversion<string>()
                   .HasMaxLength(20);

            builder.Property(o => o.DeliveryName).IsRequired().HasMaxLength(100);
            builder.Property(o => o.DeliveryPhone).IsRequired().HasMaxLength(20);
            builder.Property(o => o.Street).IsRequired().HasMaxLength(150);
            builder.Property(o => o.Area).IsRequired().HasMaxLength(100);
            builder.Property(o => o.BuildingDetails).HasMaxLength(100);
            builder.Property(o => o.Notes).HasMaxLength(300);
            builder.Property(o => o.DeliveryFee).HasPrecision(10, 2);

            // PLACES (1:N) - a customer with orders is never hard-deleted (soft delete)
            builder.HasOne(o => o.Customer)
                   .WithMany(c => c.Orders)
                   .HasForeignKey(o => o.CustomerId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(o => o.Status);
        }
    }
}
