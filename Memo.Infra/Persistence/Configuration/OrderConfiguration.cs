using Memo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Memo.Infra.Persistence.Configuration;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");
        builder.HasKey(order => order.Id);
        builder.Property(order => order.Id).ValueGeneratedNever();
        builder.Property(order => order.OrderDate).IsRequired();
        builder.Property(order => order.TypeSale).IsRequired();
        // Impede que duas operações simultâneas faturem ou alterem o mesmo pedido.
        builder.Property(order => order.Status).IsRequired().IsConcurrencyToken();
        builder.Property(order => order.Amount).IsRequired().HasPrecision(12, 2);
        builder.Property(order => order.TotalWeightKg).IsRequired().HasPrecision(18, 3);
        builder.HasIndex(order => order.Status);
        builder.HasIndex(order => order.SaleId)
            .IsUnique()
            .HasFilter(""" "IsDeleted" = false""");
        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(order => order.CustomerId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(order => order.CompanyId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
        builder.HasOne<Seller>()
            .WithMany()
            .HasForeignKey(order => order.SellerId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
        builder.HasOne<Sale>()
            .WithMany()
            .HasForeignKey(order => order.SaleId)
            .OnDelete(DeleteBehavior.ClientNoAction);
        builder.HasMany(order => order.Items)
            .WithOne()
            .HasForeignKey(item => item.OrderId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
        builder.Navigation(order => order.Items)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
