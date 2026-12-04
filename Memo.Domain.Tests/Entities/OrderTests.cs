using FluentAssertions;
using Xunit;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.Exceptions;
using Memo.Domain.ValueObjects;

namespace Memo.Domain.Tests.Entities;

public sealed class OrderTests
{
    private static readonly DateTime Date = new(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc);

    private static (Order Order, Product Product) Create(int quantity = 2)
    {
        var company = Guid.NewGuid();
        var product = new Product("1", "5kg", "Farinha", null, 25m, company);
        var order = new Order(Guid.NewGuid(), company, Guid.NewGuid(), Date, TypeSale.SALE,
            [Line(product, quantity, 80m)]);
        return (order, product);
    }

    private static SaleItem Line(Product product, int quantity, decimal price) =>
        new(product, quantity, new PriceSchedule([0m], [price], null));

    [Fact]
    public void Constructor_StartsOpenWithEstimate()
    {
        (Order order, _) = Create();

        order.Status.Should().Be(OrderStatus.OPEN);
        order.Amount.Should().Be(160m);
        order.TotalWeightKg.Should().Be(50m);
        order.Items.Should().ContainSingle().Which.UnitPrice.Should().Be(80m);
    }

    [Fact]
    public void MarkBilled_UsesSaleValuesAndBlocksChanges_UntilReopened()
    {
        (Order order, Product product) = Create();
        var sale = new Sale(order.CustomerId, order.CompanyId, order.SellerId, Date, TypeSale.SALE,
            [Line(product, 2, 90m)], 5m);

        order.MarkBilled(sale);

        order.Status.Should().Be(OrderStatus.BILLED);
        order.SaleId.Should().Be(sale.Id);
        order.Amount.Should().Be(180m);
        Action cancel = order.Cancel;
        cancel.Should().Throw<DomainException>().WithMessage("*faturado*");
        order.Reopen();
        order.Status.Should().Be(OrderStatus.OPEN);
        order.SaleId.Should().BeNull();
    }

    [Fact]
    public void Cancel_BlocksFurtherChanges()
    {
        (Order order, Product product) = Create();
        order.Cancel();

        Action update = () => order.Update(order.CustomerId, order.CompanyId, order.SellerId, Date, TypeSale.SALE,
            [Line(product, 1, 80m)]);

        update.Should().Throw<DomainException>().WithMessage("*cancelado*");
    }
}
