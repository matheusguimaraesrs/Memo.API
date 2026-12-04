using FluentAssertions;
using Memo.Application.Features.PriceTables.Commands.Import;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.IRepositories;
using NSubstitute;

namespace Memo.Application.Tests.Features.PriceTables;

public sealed class ImportPriceTableCommandHandlerTests
{
    [Fact]
    public async Task HandleAsync_Exclusion_AppliesOnlyToUnregisteredProducts()
    {
        var reader = Substitute.For<IPriceTablePdfReader>();
        var tables = Substitute.For<IPriceTableRepository>();
        var companies = Substitute.For<ICompanyRepository>();
        var products = Substitute.For<IProductRepository>();
        var company = new Company("Moinho", 5m);
        Product existing = TestSaleItem.Product(company.Id);
        var table = new PriceTable(company.Id, "RJ", new DateOnly(2026, 11, 1), [0m],
            [new PriceTableEntry(existing.Id, [10m], 9m)]);
        companies.GetByIdAsync(company.Id, Arg.Any<CancellationToken>()).Returns(company);
        products.GetByCompanyIdAsync(company.Id, Arg.Any<CancellationToken>()).Returns([existing]);
        products.GetByIdAsync(existing.Id, Arg.Any<CancellationToken>()).Returns(existing);
        tables.GetByCompanyIdAsync(company.Id, Arg.Any<CancellationToken>()).Returns(table);
        reader.Read(Arg.Any<byte[]>()).Returns(new ImportedPriceTable("RJ", new DateOnly(2026, 12, 1), [0m],
            [
                new ImportedProduct(existing.Code, "5kg", "Outro nome", 5m, [99m], 98m),
                new ImportedProduct("2", "5kg", "Retirado", 5m, [1m], 1m),
                new ImportedProduct("3", "5kg", "Importado", 5m, [2m], 2m)
            ], []));
        var handler = new ImportPriceTableCommandHandler(reader, tables, companies, products, Substitute.For<IUnitOfWork>());

        var result = await handler.HandleAsync(
            new ImportPriceTableCommand(company.Id, [1], true, [existing.Code, "2"]), CancellationToken.None);

        result.Products.Select(product => product.Code).Should().Equal(existing.Code, "3");
        result.RemovedFromTable.Should().BeEmpty();
        existing.Name.Should().Be("Outro nome");
        table.FindSchedule(existing.Id)!.FullLoadPrice.Should().Be(98m);
        table.Items.Should().HaveCount(2);
        products.Received(1).Add(Arg.Is<Product>(product => product.Code == "3"));
    }
}
