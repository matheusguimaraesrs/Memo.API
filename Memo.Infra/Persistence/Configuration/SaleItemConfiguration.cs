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
