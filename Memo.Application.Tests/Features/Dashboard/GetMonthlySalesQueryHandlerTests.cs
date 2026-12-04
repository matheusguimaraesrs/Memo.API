using FluentAssertions;
using Memo.Application.Features.Dashboard.Queries.GetMonthlySales;
using Memo.Application.Features.Dashboard.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;
using NSubstitute;
using Xunit;

namespace Memo.Application.Tests.Features.Dashboard;

public sealed class GetMonthlySalesQueryHandlerTests
{
    [Fact]
    public async Task HandleAsync_SeparatesBilledPaidAndCancelledSales()
    {
        DateOnly today = BusinessCalendar.Today;
        Sale paid = BilledSale(100m, today);
        paid.Installments.Single().MarkAsPaid(DateTimeOffset.UtcNow);
        Sale open = BilledSale(70m, today);
        Sale cancelled = BilledSale(40m, today);
        cancelled.Cancel();
        ISaleRepository sales = Substitute.For<ISaleRepository>();
        sales.GetAllWithBillingAsync(Arg.Any<CancellationToken>()).Returns(new[] { paid, open, cancelled });
        IOrderRepository orders = Substitute.For<IOrderRepository>();
        orders.GetAllAsync(Arg.Any<CancellationToken>()).Returns(Array.Empty<Order>());

        MonthlySalesResponse result = await new GetMonthlySalesQueryHandler(sales, orders)
            .HandleAsync(new GetMonthlySalesQuery(), CancellationToken.None);

        result.Months.Should().HaveCount(12);
        MonthlySalesEntry month = result.Months[today.Month - 1];
        month.Billed.Should().Be(new SalesTotal(2, 170m));
        month.Paid.Should().Be(new SalesTotal(1, 100m));
        month.Cancelled.Count.Should().Be(1);
    }

    private static Sale BilledSale(decimal unitPrice, DateOnly billingDate)
    {
        Sale sale = new(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, TypeSale.SALE,
            [TestSaleItem.Create(unitPrice)], 10m);
        sale.ConfigurePaymentTerms(1, null, 0, billingDate);
        sale.RegisterInvoice("NF", billingDate);
        return sale;
    }
}
