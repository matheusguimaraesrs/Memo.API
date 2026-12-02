using FluentAssertions;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Infra.Repositories;
using Memo.Infra.Services;
using Memo.Infra.Tests.DbContext;
using Microsoft.EntityFrameworkCore;

namespace Memo.Infra.Tests.Repositories;

public sealed class SaleRepositoryTests
{
    [Fact]
    public async Task Should_Persist_Invoice_And_Rebuild_Receivables_When_Terms_Change()
    {
        await using var context = DbContextFactory.Create();
        var repository = new SaleRepository(context, new PaginationService());
        var sale = new Sale(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItem(Guid.NewGuid(), 1, 10m)],
            10m);

        repository.Add(sale);
        await context.SaveChangesAsync(CancellationToken.None);

        sale.ConfigurePaymentTerms(
            2,
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
            30);
        sale.RegisterInvoice("NF-123", new DateOnly(2020, 12, 3));
        repository.Update(sale);
        context.ChangeTracker.DetectChanges();
        context.ChangeTracker.Entries<Installment>()
            .Should().OnlyContain(entry => entry.State == EntityState.Added);
        await context.SaveChangesAsync(CancellationToken.None);

        Sale? loadedSale = await repository.GetByIdAsync(sale.Id, CancellationToken.None);
        loadedSale.Should().NotBeNull();
        loadedSale!.Invoice.Should().NotBeNull();
        loadedSale.Invoice!.InvoiceNumber.Should().Be("NF-123");
        loadedSale.Installments.Should().HaveCount(2);
        loadedSale.Installments.Sum(installment => installment.InstallmentValue)
            .Should().Be(sale.Amount);

        loadedSale.ConfigurePaymentTerms(
            1,
            null,
            0,
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1));
        repository.Update(loadedSale);
        await context.SaveChangesAsync(CancellationToken.None);

        List<Installment> deletedInstallments = await context.Installments
            .IgnoreQueryFilters()
            .Where(installment => installment.SaleId == sale.Id)
            .ToListAsync();
        deletedInstallments.Should().HaveCount(3);
        deletedInstallments.Count(installment => installment.IsDeleted).Should().Be(2);
        loadedSale.Installments.Should().ContainSingle();
    }
}
