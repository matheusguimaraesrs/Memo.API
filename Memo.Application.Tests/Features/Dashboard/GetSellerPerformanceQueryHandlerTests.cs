using FluentAssertions;
using Memo.Application.Features.Dashboard.Queries.GetSellerPerformance;
using Memo.Application.Features.Dashboard.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;
using NSubstitute;
using Xunit;

namespace Memo.Application.Tests.Features.Dashboard;

public sealed class GetSellerPerformanceQueryHandlerTests
{
    private readonly ISaleRepository sales = Substitute.For<ISaleRepository>();
    private readonly IOrderRepository orders = Substitute.For<IOrderRepository>();
    private readonly ISellerRepository sellers = Substitute.For<ISellerRepository>();

    public GetSellerPerformanceQueryHandlerTests()
    {
        orders.GetAllAsync(Arg.Any<CancellationToken>()).Returns(Array.Empty<Order>());
        sellers.GetByIdsIncludingDeletedAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Seller>());
    }

    [Fact]
    public async Task HandleAsync_SeparatesSellersAndOrdersThemByPaidCommission()
    {
        DateOnly today = BusinessCalendar.Today;
        Seller first = new("Ana", "ana", "senha");
        Seller second = new("Bruno", "bruno", "senha");
        Sale paid = BilledSale(second.Id, 200m, today);
        paid.Installments.Single().MarkAsPaid(DateTimeOffset.UtcNow);
        Sale open = BilledSale(first.Id, 500m, today);
        sales.GetAllWithBillingAsync(Arg.Any<CancellationToken>()).Returns(new[] { paid, open });
        sellers.GetByIdsIncludingDeletedAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new[] { first, second });

        SellerPerformanceResponse result = await Handle(new GetSellerPerformanceQuery());

        result.Year.Should().Be(today.Year);
        result.Month.Should().BeNull();
        result.Sellers.Select(entry => entry.Name).Should().Equal("Bruno", "Ana");
        result.Sellers[0].Commission.Should().Be(20m);
        result.Sellers[0].SalesAmount.Should().Be(200m);
        result.Sellers[1].Commission.Should().Be(0);
        result.Sellers[1].Sales.Should().Be(1);
    }

    [Fact]
    public async Task HandleAsync_LeavesOutSellersWithoutActivityInTheMonth()
    {
        DateOnly today = BusinessCalendar.Today;
        Sale sale = BilledSale(Guid.NewGuid(), 100m, today);
        sales.GetAllWithBillingAsync(Arg.Any<CancellationToken>()).Returns(new[] { sale });
        DateOnly other = today.AddMonths(-2);

        SellerPerformanceResponse result = await Handle(new GetSellerPerformanceQuery(other.Year, other.Month));

        result.Month.Should().Be(other.Month);
        result.Sellers.Should().BeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void Validator_RejectsAnInvalidMonth(int month)
    {
        new GetSellerPerformanceValidator().Validate(new GetSellerPerformanceQuery(2026, month)).IsValid.Should().BeFalse();
    }

    private Task<SellerPerformanceResponse> Handle(GetSellerPerformanceQuery query) =>
        new GetSellerPerformanceQueryHandler(sales, orders, sellers).HandleAsync(query, CancellationToken.None);

    private static Sale BilledSale(Guid sellerId, decimal unitPrice, DateOnly billingDate)
    {
        Sale sale = new(
            Guid.NewGuid(), Guid.NewGuid(), sellerId, DateTime.UtcNow.AddDays(-1), TypeSale.SALE,
            [TestSaleItem.Create(unitPrice)], 10m);
        sale.ConfigurePaymentTerms(1, null, 0, billingDate);
        sale.RegisterInvoice("NF", billingDate);
        return sale;
    }
}
