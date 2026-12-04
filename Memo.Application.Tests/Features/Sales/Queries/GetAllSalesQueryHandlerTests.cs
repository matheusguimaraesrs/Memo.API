using Memo.Application.Tests;
using FluentAssertions;
using Memo.Application.Features.Sales.Queries.GetAll;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;
using NSubstitute;

namespace Memo.Application.Tests.Features.Sales.Queries;

public sealed class GetAllSalesQueryHandlerTests
{
    private readonly ISaleRepository _repository = Substitute.For<ISaleRepository>();
    private readonly GetAllSalesQueryHandler _handler;

    public GetAllSalesQueryHandlerTests()
    {
        _handler = new GetAllSalesQueryHandler(_repository);
    }

    [Fact]
    public async Task HandleAsync_MapsSalesAndPagination()
    {
        var customer = new Customer(
            "Customer",
            "11222333000181", "21987654321", new Memo.Domain.ValueObjects.Address(
                "01001000", "100", "Main Street", "Downtown", "São Paulo", BrazilianState.SP));
        var company = new Company("Company", 10m);
        var seller = new Seller("Seller", "seller.login", "password");
        var sale = new Sale(
            customer.Id,
            company.Id,
            seller.Id,
            DateTime.UtcNow,
            TypeSale.SALE,
            [TestSaleItem.Create(50m, 2)],
            company.CommissionPercentage);
        _repository.GetPagedAsync(1, 10, null, null, Arg.Any<CancellationToken>())
            .Returns(new PagedList<Sale>([sale], 1, 10, 12));

        var result = await _handler.HandleAsync(new GetAllSalesQuery(1, 10), CancellationToken.None);

        result.Items.Should().ContainSingle();
        result.Items[0].Id.Should().Be(sale.Id);
        result.Items[0].Commission.Should().Be(10m);
        result.Items[0].IsPaid.Should().BeFalse();
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(10);
        result.TotalItems.Should().Be(12);
        result.TotalPages.Should().Be(2);
    }
}
