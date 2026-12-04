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
    public async Task HandleAsync_SeparatesSellersAndOrdersThemBySoldAmount()
    {
        DateOnly today = BusinessCalendar.Today;
        Seller first = new("Ana", "ana", "senha");
        Seller second = new("Bruno", "bruno", "senha");
        Sale smaller = BilledSale(first.Id, 200m, today);
        Sale bigger = BilledSale(second.Id, 500m, today);
        sales.GetAllWithBillingAsync(Arg.Any<CancellationToken>()).Returns(new[] { smaller, bigger });
        sellers.GetByIdsIncludingDeletedAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new[] { first, second });

        SellerPerformanceResponse result = await Handle();

        result.Year.Should().Be(today.Year);
        result.Month.Should().Be(today.Month);
        result.Sellers.Select(entry => entry.Name).Should().Equal("Bruno", "Ana");
        result.Sellers[0].SalesAmount.Should().Be(500m);
        result.Sellers[1].SalesAmount.Should().Be(200m);
        result.Sellers[1].Sales.Should().Be(1);
    }

    [Fact]
    public async Task HandleAsync_LeavesOutSellersWithoutActivityInTheCurrentMonth()
    {
        DateOnly today = BusinessCalendar.Today;
        Sale previousMonth = BilledSale(Guid.NewGuid(), 100m, today.AddDays(-today.Day));
        sales.GetAllWithBillingAsync(Arg.Any<CancellationToken>()).Returns(new[] { previousMonth });

        SellerPerformanceResponse result = await Handle();

        result.Sellers.Should().BeEmpty();
    }

    private Task<SellerPerformanceResponse> Handle() =>
        new GetSellerPerformanceQueryHandler(sales, orders, sellers)
            .HandleAsync(new GetSellerPerformanceQuery(), CancellationToken.None);

    private static Sale BilledSale(Guid sellerId, decimal unitPrice, DateOnly billingDate)
    {
        Sale sale = new(
            Guid.NewGuid(), Guid.NewGuid(), sellerId, billingDate.AddDays(-1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), TypeSale.SALE,
            [TestSaleItem.Create(unitPrice)], 10m);
        sale.ConfigurePaymentTerms(1, null, 0, billingDate);
        sale.RegisterInvoice("NF", billingDate);
        return sale;
    }
}
