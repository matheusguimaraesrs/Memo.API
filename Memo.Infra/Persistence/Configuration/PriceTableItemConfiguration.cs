using Memo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Memo.Infra.Persistence.Configuration;

internal sealed class PriceTableItemConfiguration : IEntityTypeConfiguration<PriceTableItem>
{
    public void Configure(EntityTypeBuilder<PriceTableItem> builder)
    {
        builder.ToTable("PriceTableItems");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.PrimitiveCollection(item => item.TierPrices)
            .ElementType(element => element.HasPrecision(12, 2))
            .IsRequired();
        builder.Property(item => item.FullLoadPrice).IsRequired().HasPrecision(12, 2);
        builder.HasIndex(item => new { item.PriceTableId, item.ProductId })
            .IsUnique()
            .HasFilter(""" "IsDeleted" = false""");
        builder.HasOne<PriceTable>()
            .WithMany(table => table.Items)
            .HasForeignKey(item => item.PriceTableId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
    }
}
