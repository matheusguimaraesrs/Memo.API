using Memo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Memo.Infra.Persistence.Configuration;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");
        builder.HasKey(product => product.Id);
        builder.Property(product => product.Code).IsRequired().HasMaxLength(20);
        builder.Property(product => product.Line).IsRequired().HasMaxLength(50);
        builder.Property(product => product.Name).IsRequired().HasMaxLength(150);
        builder.HasIndex(product => new { product.CompanyId, product.Code })
            .IsUnique()
            .HasFilter(""" "IsDeleted" = false""");
        builder.Property(product => product.Description).HasMaxLength(255);
        builder.Property(product => product.WeightKg).IsRequired().HasPrecision(10, 3);
        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(product => product.CompanyId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
    }
}