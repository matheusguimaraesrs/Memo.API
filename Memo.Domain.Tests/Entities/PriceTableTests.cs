using FluentAssertions;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.Exceptions;
using Memo.Domain.ValueObjects;
using Memo.Domain.Tests;
using Xunit;

namespace Memo.Domain.Tests.Entities;

public sealed class PriceTableTests
{
    // Faixas e preços do produto 245 na tabela do Rio de Janeiro (dez/26).
    private static readonly decimal[] Tiers = [0m, 300m, 600m, 5000m];
    private static readonly decimal[] Prices = [79.12m, 76.62m, 74.62m, 74.12m];
    private const decimal FullLoad = 70.87m;

    [Theory]
    [InlineData(25, 79.12)]
    [InlineData(299.999, 79.12)]
    [InlineData(300, 76.62)]
    [InlineData(599.5, 76.62)]
    [InlineData(600, 74.62)]
    [InlineData(4999, 74.62)]
    [InlineData(5000, 74.12)]
    [InlineData(30000, 74.12)]
    public void PriceFor_SelectsTierByOrderWeight(double weight, double expected)
    {
        var schedule = new PriceSchedule(Tiers, Prices, FullLoad);

        schedule.PriceFor((decimal)weight, isFullLoad: false).Should().Be((decimal)expected);
        schedule.PriceFor((decimal)weight, isFullLoad: true).Should().Be(FullLoad);
    }

    [Theory]
    [InlineData(new double[] { })]
    [InlineData(new double[] { 10 })]
    [InlineData(new double[] { 0, 300, 300 })]
    public void Schedule_RejectsInvalidTiers(double[] tiers)
    {
        Action action = () => PriceSchedule.ValidateTierStarts(tiers.Select(tier => (decimal)tier).ToArray());

        action.Should().Throw<DomainException>();
    }

    [Fact]
    public void Sale_AboveCeiling_RequiresFullLoad()
    {
        var company = Guid.NewGuid();
        var product = new Product("1", "5kg", "Farinha", null, 25m, company);
        var table = new PriceTable(company, "RJ", new DateOnly(2026, 12, 1), [0m, 5000m],
            [new PriceTableEntry(product.Id, [80m, 75m], 70m)], 7500m);
        PriceSchedule schedule = table.FindSchedule(product.Id)!;
        Sale Create(int quantity, bool isFullLoad, TypeSale type = TypeSale.SALE) => new(
            Guid.NewGuid(), company, Guid.NewGuid(), new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc),
            type, [new SaleItem(product, quantity, schedule)], 5m, isFullLoad);

        Create(299, false).Amount.Should().Be(299 * 75m);
        Create(300, true).Amount.Should().Be(300 * 70m);
        Create(300, false, TypeSale.FREE_SAMPLE).Amount.Should().Be(0m);
        Action above = () => Create(300, false);
        above.Should().Throw<DomainException>().WithMessage("*7.500 kg*Carga fechada*");
    }

    [Fact]
    public void TableWithoutFullLoad_DoesNotAllowFullLoadSaleOrCeiling()
    {
        var company = Guid.NewGuid();
        var product = new Product("1", "5kg", "Farinha", null, 25m, company);
        var table = new PriceTable(company, "RJ", new DateOnly(2026, 12, 1), [0m],
            [new PriceTableEntry(product.Id, [80m], null)], hasFullLoad: false);
        PriceSchedule schedule = table.FindSchedule(product.Id)!;
        Sale Create(bool isFullLoad) => new(
            Guid.NewGuid(), company, Guid.NewGuid(), new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc),
            TypeSale.SALE, [new SaleItem(product, 1000, schedule)], 5m, isFullLoad);

        Create(false).Amount.Should().Be(80000m);
        Action fullLoad = () => Create(true);
        fullLoad.Should().Throw<DomainException>().WithMessage("*carga fechada*");
        Action ceiling = () => table.Update("RJ", table.ReferenceMonth, [0m], [], 100m, false);
        ceiling.Should().Throw<DomainException>().WithMessage("*teto*");
    }

    [Fact]
    public void Constructor_CeilingBelowLastTier_Throws()
    {
        Action action = () => new PriceTable(
            Guid.NewGuid(), "RJ", new DateOnly(2026, 12, 1), [0m, 5000m], [], 5000m);

        action.Should().Throw<DomainException>().WithMessage("*teto*");
    }

    [Fact]
    public void Sale_UsesTotalOrderWeightForEveryItem()
    {
        Sale sale = CreateSale(Item(quantity: 6), Item(quantity: 6));

        sale.TotalWeightKg.Should().Be(300m);
        sale.Items.Should().OnlyContain(item => item.UnitPrice == 76.62m);
        sale.Amount.Should().Be(12 * 76.62m);
    }

    [Fact]
    public void Sale_ItemsKeepRecordedPricesWhenTableChanges()
    {
        Product product = TestSaleItem.Product();
        PriceTable table = CreateTable(product, Prices);
        Sale sale = CreateSale(new SaleItem(product, 1, table.FindSchedule(product.Id)!));

        table.Update("RJ", new DateOnly(2027, 1, 1), Tiers, [new PriceTableEntry(product.Id, [1m, 1m, 1m, 1m], 1m)]);
        product.Update("999", "Outra", "Renomeado", null, 10m, product.CompanyId);

        SaleItem item = sale.Items.Single();
        item.UnitPrice.Should().Be(79.12m);
        item.ProductName.Should().Be("Test product");
        item.UnitWeightKg.Should().Be(25m);
        // Ao mudar a quantidade, a faixa é recalculada com os preços gravados.
        SaleItem changed = item.WithQuantity(24);
        CreateSale(changed).Items.Single().UnitPrice.Should().Be(74.62m);
    }

    [Fact]
    public void Update_ReplacesAndRemovesItems()
    {
        Product first = TestSaleItem.Product();
        Product second = TestSaleItem.Product();
        PriceTable table = CreateTable(first, Prices);

        table.Update("RJ", new DateOnly(2027, 1, 15), Tiers, [new PriceTableEntry(second.Id, Prices, FullLoad)]);

        table.Items.Should().ContainSingle().Which.ProductId.Should().Be(second.Id);
        table.FindSchedule(first.Id).Should().BeNull();
        table.ReferenceMonth.Should().Be(new DateOnly(2027, 1, 1));
    }

    [Fact]
    public void Update_WithInvalidPrices_DoesNotChangeTable()
    {
        Product product = TestSaleItem.Product();
        PriceTable table = CreateTable(product, Prices);

        Action action = () => table.Update(
            "Nova", new DateOnly(2027, 1, 1), Tiers, [new PriceTableEntry(product.Id, [1m], 1m)]);

        action.Should().Throw<DomainException>().WithMessage("Informe um preço para cada faixa de peso.");
        table.Name.Should().Be("RJ");
        table.FindSchedule(product.Id)!.TierPrices.Should().Equal(Prices);
    }

    private static PriceTable CreateTable(Product product, decimal[] prices) =>
        new(product.CompanyId, "RJ", new DateOnly(2026, 12, 1), Tiers,
            [new PriceTableEntry(product.Id, prices, FullLoad)]);

    private static SaleItem Item(int quantity) =>
        new(TestSaleItem.Product(), quantity, new PriceSchedule(Tiers, Prices, FullLoad));

    private static Sale CreateSale(params SaleItem[] items) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, TypeSale.SALE, items, 10m);
}
