using Memo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Memo.Infra.Persistence.Configuration;

internal sealed class SaleItemConfiguration : IEntityTypeConfiguration<SaleItem>
{
    public void Configure(EntityTypeBuilder<SaleItem> builder)
    {
        builder.ToTable("SaleItems");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.Quantity).IsRequired();
        builder.Property(item => item.UnitPrice).IsRequired().HasPrecision(12, 2);
        builder.Property(item => item.ProductCode).IsRequired().HasMaxLength(20);
        builder.Property(item => item.ProductLine).IsRequired().HasMaxLength(50);
        builder.Property(item => item.ProductName).IsRequired().HasMaxLength(150);
        builder.Property(item => item.UnitWeightKg).IsRequired().HasPrecision(10, 3);
        builder.PrimitiveCollection(item => item.TierStartsKg)
            .ElementType(element => element.HasPrecision(10, 3))
            .IsRequired();
        builder.PrimitiveCollection(item => item.TierPrices)
            .ElementType(element => element.HasPrecision(12, 2))
            .IsRequired();
        builder.Property(item => item.FullLoadPrice).IsRequired().HasPrecision(12, 2);
        builder.Property(item => item.FullLoadFromKg).HasPrecision(10, 3);
        builder.Ignore(item => item.TotalWeightKg);
        builder.HasIndex(item => item.SaleId);
        builder.HasIndex(item => item.ProductId);
        builder.HasOne<Sale>()
            .WithMany(sale => sale.Items)
            .HasForeignKey(item => item.SaleId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.ClientNoAction)
            .IsRequired();
    }
}
