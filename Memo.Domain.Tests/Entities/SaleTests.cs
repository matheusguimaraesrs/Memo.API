using FluentAssertions;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Xunit;

namespace Memo.Domain.Tests.Entities;

public sealed class SaleTests
{
    [Fact]
    public void Constructor_CalculatesAmountAndCommissionFromItems()
    {
        var customerId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var items = new[]
        {
            new SaleItem(productId, 2, 12.50m),
            new SaleItem(Guid.NewGuid(), 1, 5m),
        };

        var sale = new Sale(
            customerId,
            companyId,
            sellerId,
            DateTime.UtcNow,
            TypeSale.SALE,
            items,
            10m);

        sale.Amount.Should().Be(30m);
        sale.Commission.Should().Be(3m);
        sale.Items.Should().HaveCount(2);
        sale.Items.Should().OnlyContain(item => item.SaleId == sale.Id);
    }

    [Fact]
    public void Constructor_FreeSampleHasZeroAmountAndCommission()
    {
        var sale = new Sale(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.FREE_SAMPLE,
            [new SaleItem(Guid.NewGuid(), 3, 12.50m)],
            10m);

        sale.Amount.Should().Be(0m);
        sale.Commission.Should().Be(0m);
        sale.Items.Single().UnitPrice.Should().Be(12.50m);
    }
}
