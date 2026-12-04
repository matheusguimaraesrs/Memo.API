using FluentAssertions;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.Exceptions;
using Memo.Domain.ValueObjects;
using Xunit;

namespace Memo.Domain.Tests.Entities;

public sealed class SaleCancellationTests
{
    [Fact]
    public void Cancel_BilledAndUnpaid_VoidsInstallmentsAndKeepsInvoice()
    {
        Sale sale = BilledSale();

        sale.Cancel();

        sale.IsCancelled.Should().BeTrue();
        sale.Installments.Should().BeEmpty();
        sale.Invoice.Should().NotBeNull();
        FluentActions.Invoking(sale.Cancel).Should().Throw<DomainException>();
    }

    [Fact]
    public void Cancel_WithPaidInstallment_IsRejected()
    {
        Sale sale = BilledSale();
        sale.Installments.Single().MarkAsPaid(DateTimeOffset.UtcNow);

        FluentActions.Invoking(sale.Cancel).Should().Throw<DomainException>();

        sale.IsCancelled.Should().BeFalse();
        sale.Installments.Should().HaveCount(1);
    }

    [Fact]
    public void CancelledSale_CannotChangePaymentTerms()
    {
        Sale sale = BilledSale();
        sale.Cancel();

        FluentActions.Invoking(() => sale.ConfigurePaymentTerms(1, null, 0, BusinessCalendar()))
            .Should().Throw<DomainException>().WithMessage("Esta venda está cancelada.");
    }

    private static DateOnly BusinessCalendar() => Memo.Domain.Common.BusinessCalendar.Today;

    private static Sale BilledSale()
    {
        Product product = new("1", "FARINHA 25kg", "Test product", null, 25m, Guid.NewGuid());
        Sale sale = new(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow.AddDays(-1), TypeSale.SALE,
            [new SaleItem(product, 1, new PriceSchedule([0m], [100m], 100m))], 10m);
        sale.ConfigurePaymentTerms(1, null, 0, BusinessCalendar());
        sale.RegisterInvoice("NF", BusinessCalendar());
        return sale;
    }
}
