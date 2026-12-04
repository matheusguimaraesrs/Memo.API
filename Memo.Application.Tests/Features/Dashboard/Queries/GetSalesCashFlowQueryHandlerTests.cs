using Memo.Application.Tests;
using FluentAssertions;
using Memo.Application.Features.Dashboard.Queries.GetSalesCashFlow;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;
using NSubstitute;

namespace Memo.Application.Tests.Features.Dashboard.Queries;

public sealed class GetSalesCashFlowQueryHandlerTests
{
    [Fact]
    public async Task HandleAsync_ReturnsInstallmentsFromInvoicedSalesWithPaymentState()
    {
        Guid customerId = Guid.NewGuid();
        Guid companyId = Guid.NewGuid();
        Guid sellerId = Guid.NewGuid();
        DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);
        var sale = new Sale(
            customerId,
            companyId,
            sellerId,
            DateTime.UtcNow,
            TypeSale.SALE,
            [TestSaleItem.Create(50m, 2)],
            10m);
        sale.ConfigurePaymentTerms(2, today.AddDays(1), 30);
        sale.RegisterInvoice("NF-123", today);
        sale.Installments.First().MarkAsPaid(DateTimeOffset.UtcNow);

        ISaleRepository repository = Substitute.For<ISaleRepository>();
        repository.GetInvoicedWithInstallmentsAsync(Arg.Any<CancellationToken>())
            .Returns([sale]);
        var handler = new GetSalesCashFlowQueryHandler(repository);

        var result = await handler.HandleAsync(new GetSalesCashFlowQuery(), CancellationToken.None);

        result.Should().HaveCount(2);
        result[0].IsPaid.Should().BeTrue();
        result[0].Amount.Should().Be(50m);
        result[0].PaidAt.Should().NotBeNull();
        result.Select(entry => entry.Commission).Should().Equal(5m, 5m);
        result[1].IsPaid.Should().BeFalse();
        result[1].Amount.Should().Be(50m);
        result[1].PaidAt.Should().BeNull();
    }
}
