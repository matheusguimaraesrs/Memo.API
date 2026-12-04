using Memo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Memo.Infra.Persistence.Configuration;

internal sealed class InstallmentConfiguration : IEntityTypeConfiguration<Installment>
{
    public void Configure(EntityTypeBuilder<Installment> builder)
    {
        builder.ToTable("Installments");
        builder.HasKey(installment => installment.Id);
        builder.Property(installment => installment.Id).ValueGeneratedNever();
        builder.Property(installment => installment.InstallmentNumber).IsRequired();
        builder.Property(installment => installment.DueDate).IsRequired();
        builder.Property(installment => installment.InstallmentValue)
            .IsRequired()
            .HasPrecision(12, 2);
        builder.Property(installment => installment.PaidAt);
        builder.Ignore(installment => installment.IsPaid);
        builder.HasIndex(installment => new { installment.SaleId, installment.InstallmentNumber })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = false");
        builder.HasOne<Sale>()
            .WithMany(sale => sale.Installments)
            .HasForeignKey(installment => installment.SaleId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
    }
}
