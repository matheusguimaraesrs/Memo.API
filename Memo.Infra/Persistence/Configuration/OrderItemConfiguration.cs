using Memo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Memo.Infra.Persistence.Configuration;

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.Quantity).IsRequired();
        builder.Property(item => item.ProductCode).IsRequired().HasMaxLength(20);
        builder.Property(item => item.ProductName).IsRequired().HasMaxLength(150);
        builder.Property(item => item.UnitWeightKg).IsRequired().HasPrecision(10, 3);
        builder.Property(item => item.UnitPrice).IsRequired().HasPrecision(12, 2);
        builder.HasIndex(item => item.OrderId);
        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
    }
}
