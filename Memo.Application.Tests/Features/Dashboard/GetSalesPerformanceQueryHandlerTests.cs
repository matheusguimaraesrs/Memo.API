using FluentAssertions;
using Memo.Application.Features.Dashboard.Queries.GetSalesPerformance;
using Memo.Application.Features.Dashboard.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;
using NSubstitute;
using Xunit;

namespace Memo.Application.Tests.Features.Dashboard;

public sealed class GetSalesPerformanceQueryHandlerTests
{
    [Fact]
    public async Task HandleAsync_ComparesOrdersWithSamePeriodOfPreviousYear()
    {
        DateOnly today = BusinessCalendar.Today;
        DateOnly start = new(today.Year, 1, 1);
        ISaleRepository sales = Substitute.For<ISaleRepository>();
        sales.GetInvoicedWithInstallmentsAsync(Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Sale>());
        IOrderRepository orders = Substitute.For<IOrderRepository>();
        orders.CountPlacedBetweenAsync(start, today, Arg.Any<CancellationToken>()).Returns(24);
        orders.CountPlacedBetweenAsync(start.AddYears(-1), today.AddYears(-1), Arg.Any<CancellationToken>())
            .Returns(20);
        orders.CountCancelledBetweenAsync(start, today, Arg.Any<CancellationToken>()).Returns(3);
        GetSalesPerformanceQueryHandler handler = new(sales, orders);

        SalesPerformanceResponse result = await handler.HandleAsync(new GetSalesPerformanceQuery(), CancellationToken.None);

        result.Orders.Should().Be(24);
        result.PreviousOrders.Should().Be(20);
        result.MonthlyOrderAverage.Should().Be(Math.Round(24m / today.Month, 1));
        result.CancelledOrders.Should().Be(3);
        result.PreviousCancelledOrders.Should().Be(0);
        result.MonthlyCancelledAverage.Should().Be(Math.Round(3m / today.Month, 1));
        result.Revenue.Should().Be(0);
    }

    [Fact]
    public async Task HandleAsync_CountsOnlyTheCommissionOfPaidInstallmentsAsRevenue()
    {
        DateOnly today = BusinessCalendar.Today;
        Sale paid = BilledSale(100m, today);
        paid.Installments.Single().MarkAsPaid(DateTimeOffset.UtcNow);
        Sale open = BilledSale(70m, today);
        ISaleRepository sales = Substitute.For<ISaleRepository>();
        sales.GetInvoicedWithInstallmentsAsync(Arg.Any<CancellationToken>()).Returns(new[] { paid, open });
        GetSalesPerformanceQueryHandler handler = new(sales, Substitute.For<IOrderRepository>());

        SalesPerformanceResponse result = await handler.HandleAsync(new GetSalesPerformanceQuery(), CancellationToken.None);

        result.Revenue.Should().Be(10m);
        result.PreviousRevenue.Should().Be(0);
    }

    private static Sale BilledSale(decimal unitPrice, DateOnly billingDate)
    {
        Sale sale = new(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow.AddDays(-1), TypeSale.SALE,
            [TestSaleItem.Create(unitPrice)], 10m);
        sale.ConfigurePaymentTerms(1, null, 0, billingDate);
        sale.RegisterInvoice("NF", billingDate);
        return sale;
    }
}
