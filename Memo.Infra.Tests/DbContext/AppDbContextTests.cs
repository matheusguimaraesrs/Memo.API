using FluentAssertions;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Memo.Infra.Tests.DbContext;

public sealed class AppDbContextTests
{
    [Fact]
    public async Task Should_Set_CreatedBy_When_Added()
    {
        await using var context = DbContextFactory.Create();

        var seller = new Seller(
            name: "Test seller",
            login: "test.login",
            password: "test-password");

        await context.Sellers.AddAsync(seller);
        await context.SaveChangesAsync(CancellationToken.None);

        seller.CreatedBy.Should().Be("test-user");
        seller.CreatedAt.Should().NotBe(default);
    }

    [Fact]
    public async Task Should_Set_UpdatedBy_When_Modified()
    {
        await using var context = DbContextFactory.Create();

        var seller = new Seller("Test seller", "test.login", "test-password");

        await context.Sellers.AddAsync(seller);
        await context.SaveChangesAsync(CancellationToken.None);

        var createdAt = seller.CreatedAt;
        var createdBy = seller.CreatedBy;

        seller.Update("Updated seller", "updated.login", "updated-password");
        await context.SaveChangesAsync(CancellationToken.None);

        seller.UpdatedBy.Should().Be("test-user");
        seller.UpdatedAt.Should().NotBeNull();
        seller.CreatedAt.Should().Be(createdAt);
        seller.CreatedBy.Should().Be(createdBy);
    }

    [Fact]
    public async Task Should_Soft_Delete_When_Deleted()
    {
        await using var context = DbContextFactory.Create();

        var seller = new Seller("Test seller", "test.login", "test-password");

        await context.Sellers.AddAsync(seller);
        await context.SaveChangesAsync(CancellationToken.None);

        context.Sellers.Remove(seller);
        await context.SaveChangesAsync(CancellationToken.None);

        seller.IsDeleted.Should().BeTrue();
        seller.DeletedBy.Should().Be("test-user");
        seller.DeletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Should_Not_Return_Soft_Deleted_Entities_By_Default()
    {
        await using var context = DbContextFactory.Create();

        var seller = new Seller("Test seller", "test.login", "test-password");

        await context.Sellers.AddAsync(seller);
        await context.SaveChangesAsync(CancellationToken.None);

        context.Sellers.Remove(seller);
        await context.SaveChangesAsync(CancellationToken.None);

        var result = await context.Sellers
            .FirstOrDefaultAsync(item => item.Id == seller.Id);

        result.Should().BeNull();
    }

    [Fact]
    public async Task Should_Return_Soft_Deleted_Entities_When_Query_Filters_Are_Ignored()
    {
        await using var context = DbContextFactory.Create();

        var seller = new Seller("Test seller", "test.login", "test-password");

        await context.Sellers.AddAsync(seller);
        await context.SaveChangesAsync(CancellationToken.None);

        context.Sellers.Remove(seller);
        await context.SaveChangesAsync(CancellationToken.None);

        var result = await context.Sellers
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(item => item.Id == seller.Id);

        result.Should().NotBeNull();
        result!.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task Should_Keep_Sale_History_When_Company_And_Seller_Are_Soft_Deleted()
    {
        await using var context = DbContextFactory.Create();

        var company = new Company("Test company", 10m);
        var seller = new Seller("Test seller", "test.login", "test-password");
        var product = new Product("Test product", null, 25m, company.Id);
        var customer = new Customer(
            "Test customer",
            "11222333000181", "21987654321", new Address("01001000", "100", "Main Street", "Downtown", "São Paulo", BrazilianState.SP));
        var sale = new Sale(
            customer.Id,
            company.Id,
            seller.Id,
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItem(product.Id, 4, product.UnitPrice)],
            10m);

        await context.AddRangeAsync(company, seller, customer, product, sale);
        await context.SaveChangesAsync(CancellationToken.None);

        context.Companies.Remove(company);
        context.Sellers.Remove(seller);
        await context.SaveChangesAsync(CancellationToken.None);

        var persistedSale = await context.Sales.SingleAsync(item => item.Id == sale.Id);
        persistedSale.CompanyId.Should().Be(company.Id);
        persistedSale.SellerId.Should().Be(seller.Id);
        (await context.Companies.IgnoreQueryFilters().SingleAsync(item => item.Id == company.Id))
            .IsDeleted.Should().BeTrue();
        (await context.Sellers.IgnoreQueryFilters().SingleAsync(item => item.Id == seller.Id))
            .IsDeleted.Should().BeTrue();
        (await context.Customers.SingleAsync(item => item.Id == customer.Id)).Should().NotBeNull();
        sale.Amount.Should().Be(100m);
        sale.Items.Single().SaleId.Should().Be(sale.Id);
    }

    [Fact]
    public async Task Should_Soft_Delete_SaleItems_With_Sale()
    {
        await using var context = DbContextFactory.Create();

        var company = new Company("Test company", 10m);
        var seller = new Seller("Test seller", "test.login", "test-password");
        var customer = new Customer(
            "Test customer",
            "11222333000181", "21987654321", new Address("01001000", "100", "Main Street", "Downtown", "São Paulo", BrazilianState.SP));
        var product = new Product("Test product", null, 25m, company.Id);
        var sale = new Sale(
            customer.Id,
            company.Id,
            seller.Id,
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItem(product.Id, 1, product.UnitPrice)],
            company.CommissionPercentage);
        SaleItem saleItem = sale.Items.Single();

        await context.AddRangeAsync(company, seller, customer, product, sale);
        await context.SaveChangesAsync(CancellationToken.None);

        context.Sales.Remove(sale);
        await context.SaveChangesAsync(CancellationToken.None);

        var persistedItem = await context.SaleItems
            .IgnoreQueryFilters()
            .SingleAsync(item => item.Id == saleItem.Id);
        persistedItem.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task Should_Replace_SaleItems_When_Sale_Is_Updated()
    {
        await using var context = DbContextFactory.Create();

        var company = new Company("Test company", 10m);
        var seller = new Seller("Test seller", "test.login", "test-password");
        var customer = new Customer(
            "Test customer",
            "11222333000181", "21987654321", new Address("01001000", "100", "Main Street", "Downtown", "São Paulo", BrazilianState.SP));
        var product = new Product("Test product", null, 25m, company.Id);
        var sale = new Sale(
            customer.Id,
            company.Id,
            seller.Id,
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItem(product.Id, 2, product.UnitPrice)],
            company.CommissionPercentage);

        await context.AddRangeAsync(company, seller, customer, product, sale);
        await context.SaveChangesAsync(CancellationToken.None);

        var trackedSale = await context.Sales
            .Include(item => item.Items)
            .SingleAsync(item => item.Id == sale.Id);
        Guid previousItemId = trackedSale.Items.Single().Id;
        trackedSale.Update(
            customer.Id,
            company.Id,
            seller.Id,
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItem(product.Id, 4, product.UnitPrice)],
            company.CommissionPercentage);
        context.Entry(trackedSale).State = EntityState.Modified;
        foreach (SaleItem item in trackedSale.Items)
            context.Entry(item).State = EntityState.Added;
        await context.SaveChangesAsync(CancellationToken.None);

        var persistedItems = await context.SaleItems
            .IgnoreQueryFilters()
            .Where(item => item.SaleId == sale.Id)
            .ToListAsync();
        persistedItems.Should().HaveCount(2);
        persistedItems.Single(item => item.Id == previousItemId).IsDeleted.Should().BeTrue();
        persistedItems.Single(item => !item.IsDeleted).Quantity.Should().Be(4);
        trackedSale.Amount.Should().Be(100m);
    }
}