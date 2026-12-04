using FluentAssertions;
using Memo.Domain.Entities;
using Memo.Infra.Persistence;
using Memo.Infra.Repositories;
using Memo.Infra.Services;
using Memo.Infra.Tests.DbContext;
using Microsoft.EntityFrameworkCore;

namespace Memo.Infra.Tests.Repositories;

public sealed class ProductRepositoryTests
{
    private static Product CreateProduct(
        string name = "Test product",
        string description = "Test description",
        decimal weightKg = 25m,
        Guid? companyId = null,
        string code = "1",
        string line = "Linha")
    {
        return new Product(
            code,
            line,
            name,
            description,
            weightKg,
            companyId ?? Guid.NewGuid());
    }

    private static ProductRepository CreateRepository(AppDbContext context)
    {
        return new ProductRepository(context, new PaginationService());
    }

    [Fact]
    public async Task GetPagedAndLines_FilterByLine()
    {
        await using var context = DbContextFactory.Create();
        var companyId = Guid.NewGuid();
        context.Products.AddRange(
            new Product("1", "5kg", "A", null, 25m, companyId),
            new Product("2", "5KG", "B", null, 25m, companyId),
            new Product("3", "MASSAS", "C", null, 6m, companyId),
            new Product("4", "FERMENTO", "D", null, 2m, Guid.NewGuid()));
        await context.SaveChangesAsync(CancellationToken.None);
        var repository = CreateRepository(context);

        var page = await repository.GetPagedAsync(1, 10, null, companyId, "5kg", CancellationToken.None);
        var lines = await repository.GetLinesAsync(companyId, CancellationToken.None);

        page.Items.Select(product => product.Code).Should().Equal("1", "2");
        lines.Should().HaveCount(2).And.Contain("MASSAS");
    }

    [Fact]
    public async Task Should_Create_Product()
    {
        await using var context = DbContextFactory.Create();
        var repository = CreateRepository(context);
        var product = CreateProduct();

        var result = repository.Add(product);
        await context.SaveChangesAsync(CancellationToken.None);

        result.Should().BeSameAs(product);
        (await context.Products.FindAsync(product.Id)).Should().NotBeNull();
    }

    [Fact]
    public async Task Should_Return_Product_By_Id()
    {
        await using var context = DbContextFactory.Create();
        var repository = CreateRepository(context);
        var product = CreateProduct();

        repository.Add(product);
        await context.SaveChangesAsync(CancellationToken.None);

        var result = await repository.GetByIdAsync(
            product.Id,
            CancellationToken.None);

        result.Should().NotBeNull();
        result!.Id.Should().Be(product.Id);
    }

    [Fact]
    public async Task Should_Return_Null_When_Product_Does_Not_Exist()
    {
        await using var context = DbContextFactory.Create();
        var repository = CreateRepository(context);

        var result = await repository.GetByIdAsync(
            Guid.NewGuid(),
            CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task Should_Return_Paged_Products()
    {
        await using var context = DbContextFactory.Create();
        var repository = CreateRepository(context);

        repository.Add(CreateProduct("Zebra"));
        repository.Add(CreateProduct("alpha"));
        repository.Add(CreateProduct("Beta"));
        await context.SaveChangesAsync(CancellationToken.None);

        var result = await repository.GetPagedAsync(
            1,
            20,
            null,
            null,
            null,
            CancellationToken.None);

        result.Items.Should().HaveCount(3);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(20);
        result.TotalItems.Should().Be(3);
        result.TotalPages.Should().Be(1);
        result.Items.Select(product => product.Name).Should().Equal("alpha", "Beta", "Zebra");
    }

    [Theory]
    [InlineData("CAFÉ", false, new[] { "Café torrado", "Xícara" })]
    [InlineData("  café ", true, new[] { "Café torrado" })]
    [InlineData(null, true, new[] { "Café torrado", "Filtro de papel" })]
    [InlineData("inexistente", false, new string[0])]
    [InlineData("   ", false, new[] { "Café torrado", "Filtro de papel", "Xícara" })]
    public async Task Should_Filter_Products_By_Search_And_Company(
        string? search,
        bool filterByCompany,
        string[] expectedNames)
    {
        await using var context = DbContextFactory.Create();
        var repository = CreateRepository(context);
        Guid companyId = Guid.NewGuid();

        repository.Add(CreateProduct("Café torrado", "Pacote de 500 g", companyId: companyId));
        repository.Add(CreateProduct("Filtro de papel", "Caixa com 30", companyId: companyId));
        repository.Add(CreateProduct("Xícara", "Para café expresso"));
        await context.SaveChangesAsync(CancellationToken.None);

        var result = await repository.GetPagedAsync(
            1,
            10,
            search,
            filterByCompany ? companyId : null,
            null,
            CancellationToken.None);

        result.Items.Select(product => product.Name).Should().Equal(expectedNames);
        result.TotalItems.Should().Be(expectedNames.Length);
    }

    [Fact]
    public async Task Should_Update_Product()
    {
        await using var context = DbContextFactory.Create();
        var repository = CreateRepository(context);
        var product = CreateProduct();

        repository.Add(product);
        await context.SaveChangesAsync(CancellationToken.None);

        Guid updatedCompanyId = Guid.NewGuid();
        product.Update(
            "2",
            "5kg",
            "Updated product",
            "Updated description",
            5m,
            updatedCompanyId);
        repository.Update(product);
        await context.SaveChangesAsync(CancellationToken.None);

        var updatedProduct = await repository.GetByIdAsync(
            product.Id,
            CancellationToken.None);

        updatedProduct.Should().NotBeNull();
        updatedProduct!.Name.Should().Be("Updated product");
        updatedProduct.Description.Should().Be("Updated description");
        updatedProduct.WeightKg.Should().Be(5m);
        updatedProduct.Code.Should().Be("2");
        updatedProduct.CompanyId.Should().Be(updatedCompanyId);
    }

    [Fact]
    public async Task Should_Soft_Delete_Product()
    {
        await using var context = DbContextFactory.Create();
        var repository = CreateRepository(context);
        var product = CreateProduct();

        repository.Add(product);
        await context.SaveChangesAsync(CancellationToken.None);

        repository.Delete(product);
        await context.SaveChangesAsync(CancellationToken.None);

        (await repository.GetByIdAsync(
            product.Id,
            CancellationToken.None)).Should().BeNull();

        var deletedProduct = await context.Products
            .IgnoreQueryFilters()
            .SingleAsync(value => value.Id == product.Id);

        deletedProduct.IsDeleted.Should().BeTrue();
        deletedProduct.DeletedAt.Should().NotBeNull();
        deletedProduct.DeletedBy.Should().Be("test-user");
    }
}
