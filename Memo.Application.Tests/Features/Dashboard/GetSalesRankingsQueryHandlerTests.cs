using Memo.Application.Tests;
using FluentAssertions;
using Memo.Application.Features.Dashboard.Queries.GetSalesRankings;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;
using NSubstitute;

namespace Memo.Application.Tests.Features.Dashboard;

public sealed class GetSalesRankingsQueryHandlerTests
{
    [Fact]
    public async Task HandleAsync_RanksCompaniesCustomersAndProducts()
    {
        var sales = Substitute.For<ISaleRepository>();
        var companies = Substitute.For<ICompanyRepository>();
        var customers = Substitute.For<ICustomerRepository>();
        var products = Substitute.For<IProductRepository>();
        Guid bigCompany = Guid.NewGuid(), smallCompany = Guid.NewGuid();
        Product product = TestSaleItem.Product();
        Guid[] customerIds = Enumerable.Range(0, 6).Select(_ => Guid.NewGuid()).ToArray();
        // Seis clientes com valores 60, 50, 40, 30, 20 e 10.
        Sale[] billed = customerIds.Select((customerId, index) => new Sale(
            customerId, index == 0 ? bigCompany : smallCompany, Guid.NewGuid(), DateTime.UtcNow, TypeSale.SALE,
            [TestSaleItem.Create(10m, 6 - index, product)], 10m)).ToArray();
        sales.GetBilledBetweenWithItemsAsync(Arg.Any<DateOnly>(), Arg.Any<DateOnly>(), Arg.Any<CancellationToken>())
            .Returns(billed);
        companies.GetByIdsIncludingDeletedAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([]);
        customers.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns([]);
        products.GetByIdsIncludingDeletedAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([]);

        var result = await new GetSalesRankingsQueryHandler(sales, companies, customers, products)
            .HandleAsync(new GetSalesRankingsQuery(), CancellationToken.None);

        result.Companies.Select(entry => entry.Amount).Should().Equal(150m, 60m);
        result.Companies[0].Id.Should().Be(smallCompany);
        result.Companies[0].Share.Should().Be(0.7143m);
        result.Customers.Select(entry => entry.Amount).Should().Equal(60m, 50m, 40m, 30m, 20m);
        result.Customers[0].Share.Should().Be(0.3m);
        var ranked = result.Products.Should().ContainSingle().Subject;
        ranked.Units.Should().Be(21);
        ranked.Amount.Should().Be(210m);
    }
}
