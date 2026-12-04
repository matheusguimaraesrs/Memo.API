using FluentAssertions;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Infra.Repositories;
using Memo.Infra.Services;
using Memo.Infra.Tests.DbContext;

namespace Memo.Infra.Tests.Repositories;

public sealed class DateRangeFilterTests
{
    [Fact]
    public async Task GetPagedAsync_KeepsOnlySalesInsideTheRangeIncludingTheEnds()
    {
        await using var context = DbContextFactory.Create();
        context.Sales.AddRange(SaleOn(1), SaleOn(5), SaleOn(10), SaleOn(11));
        await context.SaveChangesAsync(CancellationToken.None);
        SaleRepository repository = new(context, new PaginationService());

        PagedList<Sale> filtered = await repository.GetPagedAsync(
            1, 10, new DateOnly(2026, 3, 5), new DateOnly(2026, 3, 10), CancellationToken.None);
        PagedList<Sale> open = await repository.GetPagedAsync(1, 10, null, null, CancellationToken.None);

        filtered.Items.Select(sale => sale.SaleDate.Day).Should().BeEquivalentTo([5, 10]);
        filtered.TotalItems.Should().Be(2);
        open.TotalItems.Should().Be(4);
    }

    [Fact]
    public async Task GetYearsAsync_ListsEachYearWithSalesOnce()
    {
        await using var context = DbContextFactory.Create();
        context.Sales.AddRange(SaleOn(1), SaleOn(5));
        await context.SaveChangesAsync(CancellationToken.None);

        IReadOnlyList<int> years = await new SaleRepository(context, new PaginationService())
            .GetYearsAsync(CancellationToken.None);

        years.Should().Equal(2026);
    }

    private static Sale SaleOn(int day) => new(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new DateTime(2026, 3, day, 0, 0, 0, DateTimeKind.Utc),
        TypeSale.SALE, [TestSaleItem.Create(10m)], 5m);
}
