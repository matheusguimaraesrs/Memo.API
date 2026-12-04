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
    [Theory]
    [InlineData("2025-12-31", false)]
    [InlineData("2026-01-01", true)]
    [InlineData("2026-07-01", false)]
    [InlineData(null, false)]
    public async Task Should_Return_Sales_Billed_In_Range(string? billingDate, bool expected)
    {
        await using var context = DbContextFactory.Create();
        var repository = new SaleRepository(context, new PaginationService());
        var sale = new Sale(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new DateTime(2020, 1, 1, 12, 0, 0, DateTimeKind.Utc), TypeSale.SALE,
            [new SaleItem(Guid.NewGuid(), 1, 10m)], 10m);
        sale.ConfigurePaymentTerms(1, null, 0, new DateOnly(2027, 1, 1));
        if (billingDate is not null)
            sale.RegisterInvoice("NF-1", DateOnly.Parse(billingDate, System.Globalization.CultureInfo.InvariantCulture));
        repository.Add(sale);
        await context.SaveChangesAsync(CancellationToken.None);

        var result = await repository.GetBilledBetweenWithItemsAsync(
            new DateOnly(2026, 1, 1), new DateOnly(2026, 6, 30), CancellationToken.None);

        result.Should().HaveCount(expected ? 1 : 0);
    }

    [Theory]
    [InlineData(-1, true, false, true)]
    [InlineData(0, true, false, false)]
    [InlineData(1, true, false, false)]
    [InlineData(-1, true, true, false)]
    [InlineData(-1, false, false, false)]
    public async Task Should_Return_Only_Invoiced_Sales_With_Overdue_Unpaid_Installments(
        int dueInDays,
        bool invoiced,
        bool paid,
        bool expected)
    {
        await using var context = DbContextFactory.Create();
        var repository = new SaleRepository(context, new PaginationService());
        DateOnly today = new(2026, 6, 15);
        var sale = new Sale(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new DateTime(2020, 1, 1, 12, 0, 0, DateTimeKind.Utc), TypeSale.SALE,
            [new SaleItem(Guid.NewGuid(), 1, 10m)], 10m);
        sale.ConfigurePaymentTerms(1, null, 0, today.AddDays(dueInDays));
        if (invoiced)
            sale.RegisterInvoice("NF-1", new DateOnly(2020, 1, 1));
        if (paid)
            sale.Installments.Single().MarkAsPaid(DateTimeOffset.UtcNow);
        repository.Add(sale);
        await context.SaveChangesAsync(CancellationToken.None);

        var result = await repository.GetOverdueAsync(today, CancellationToken.None);

        result.Should().HaveCount(expected ? 1 : 0);
    }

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
