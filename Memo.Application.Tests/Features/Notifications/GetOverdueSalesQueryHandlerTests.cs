using Memo.Application.Tests;
using FluentAssertions;
using Memo.Application.Features.Notifications.Queries.GetOverdueSales;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;
using NSubstitute;

namespace Memo.Application.Tests.Features.Notifications;

public sealed class GetOverdueSalesQueryHandlerTests
{
    private readonly ISaleRepository _sales = Substitute.For<ISaleRepository>();
    private readonly ICustomerRepository _customers = Substitute.For<ICustomerRepository>();

    [Fact]
    public async Task HandleAsync_SumsOnlyOverdueInstallments()
    {
        DateOnly today = BusinessCalendar.Today;
        var sale = new Sale(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new DateTime(2020, 1, 1, 12, 0, 0, DateTimeKind.Utc), TypeSale.SALE,
            [TestSaleItem.Create(90m, 1)], 10m);
        sale.ConfigurePaymentTerms(3, today.AddDays(-40), 30);
        sale.RegisterInvoice("NF-1", new DateOnly(2020, 1, 1));
        _sales.GetOverdueAsync(today, Arg.Any<CancellationToken>()).Returns([sale]);
        _customers.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([]);

        var result = await new GetOverdueSalesQueryHandler(_sales, _customers)
            .HandleAsync(new GetOverdueSalesQuery(), CancellationToken.None);

        var notification = result.Should().ContainSingle().Subject;
        notification.SaleId.Should().Be(sale.Id);
        notification.CustomerName.Should().BeNull();
        notification.InvoiceNumber.Should().Be("NF-1");
        notification.OverdueInstallments.Should().Be(2);
        notification.OverdueAmount.Should().Be(60m);
        notification.OldestDueDate.Should().Be(today.AddDays(-40));
        notification.DaysOverdue.Should().Be(40);
    }
}
