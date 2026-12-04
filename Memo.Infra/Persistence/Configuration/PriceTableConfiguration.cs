using Memo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Memo.Infra.Persistence.Configuration;

internal sealed class PriceTableConfiguration : IEntityTypeConfiguration<PriceTable>
{
    public void Configure(EntityTypeBuilder<PriceTable> builder)
    {
        builder.ToTable("PriceTables");
        builder.HasKey(table => table.Id);
        builder.Property(table => table.Id).ValueGeneratedNever();
        builder.Property(table => table.Name).IsRequired().HasMaxLength(100);
        builder.Property(table => table.ReferenceMonth).IsRequired();
        builder.PrimitiveCollection(table => table.TierStartsKg)
            .ElementType(element => element.HasPrecision(10, 3))
            .IsRequired();
        builder.Property(table => table.FullLoadFromKg).HasPrecision(10, 3);
        builder.HasIndex(table => table.CompanyId)
            .IsUnique()
            .HasFilter(""" "IsDeleted" = false""");
        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(table => table.CompanyId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
    }
}
