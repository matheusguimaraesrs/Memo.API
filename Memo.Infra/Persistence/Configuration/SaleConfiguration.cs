using Memo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Memo.Infra.Persistence.Configuration;

internal sealed class SaleConfiguration : IEntityTypeConfiguration<Sale>
{
    public void Configure(EntityTypeBuilder<Sale> builder)
    {
        builder.ToTable("Sale");
        builder.HasKey(sale => sale.Id);
        builder.Property(sale => sale.Amount).IsRequired().HasPrecision(12, 2);
        builder.Property(sale => sale.Commission).IsRequired().HasPrecision(12, 2);
        builder.Property(sale => sale.IsFullLoad).IsRequired();
        builder.Property(sale => sale.TotalWeightKg).IsRequired().HasPrecision(18, 3);
        builder.Property(sale => sale.SaleDate).IsRequired();
        builder.Property(sale => sale.TypeSale).IsRequired();
        builder.Property(sale => sale.InstallmentCount).IsRequired().HasDefaultValue(1);
        builder.Property(sale => sale.FirstInstallmentDueDate);
        builder.Property(sale => sale.InstallmentIntervalDays).IsRequired().HasDefaultValue(0);
        builder.Property(sale => sale.CashDueDate);
        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(sale => sale.CustomerId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(sale => sale.CompanyId)
            .OnDelete(DeleteBehavior.ClientNoAction)
            .IsRequired();
        builder.HasOne<Seller>()
            .WithMany()
            .HasForeignKey(sale => sale.SellerId)
            .OnDelete(DeleteBehavior.ClientNoAction)
            .IsRequired();
        builder.HasMany(sale => sale.Items)
            .WithOne()
            .HasForeignKey(item => item.SaleId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
        builder.Navigation(sale => sale.Items)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(sale => sale.Installments)
            .WithOne()
            .HasForeignKey(installment => installment.SaleId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
        builder.Navigation(sale => sale.Installments)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasOne(sale => sale.Invoice)
            .WithOne()
            .HasForeignKey<Invoice>(invoice => invoice.SaleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}