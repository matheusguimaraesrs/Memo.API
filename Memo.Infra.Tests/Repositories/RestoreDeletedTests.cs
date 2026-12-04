using FluentAssertions;
using Memo.Domain.Entities;
using Memo.Infra.Persistence;
using Memo.Infra.Repositories;
using Memo.Infra.Services;
using Memo.Infra.Tests.DbContext;
using Microsoft.EntityFrameworkCore;

namespace Memo.Infra.Tests.Repositories;

public sealed class RestoreDeletedTests
{
    [Fact]
    public async Task Should_Find_Only_The_Latest_Deleted_Company_By_Name()
    {
        await using AppDbContext context = DbContextFactory.Create();
        var repository = new CompanyRepository(context, new PaginationService());
        var older = new Company("Moinho", 5m);
        var latest = new Company("MOINHO", 6m);
        context.AddRange(older, latest, new Company("Outra", 1m));
        await context.SaveChangesAsync(CancellationToken.None);

        (await repository.GetDeletedByNameAsync("moinho", CancellationToken.None)).Should().BeNull();

        context.Remove(older);
        await context.SaveChangesAsync(CancellationToken.None);
        context.Remove(latest);
        await context.SaveChangesAsync(CancellationToken.None);

        Company? found = await repository.GetDeletedByNameAsync(" Moinho ", CancellationToken.None);

        found!.Id.Should().Be(latest.Id);
        found.Restore();
        await context.SaveChangesAsync(CancellationToken.None);
        (await context.Companies.SingleAsync(company => company.Id == latest.Id)).DeletedAt.Should().BeNull();
    }

    [Fact]
    public async Task Should_Restore_Price_Removed_From_Table()
    {
        await using AppDbContext context = DbContextFactory.Create();
        var repository = new PriceTableRepository(context);
        Guid productId = Guid.NewGuid();
        var entry = new PriceTableEntry(productId, [10m], 9m);
        var table = new PriceTable(Guid.NewGuid(), "RJ", new DateOnly(2026, 12, 1), [0m], [entry]);
        repository.Add(table);
        await context.SaveChangesAsync(CancellationToken.None);
        Guid itemId = table.Items.Single().Id;

        table.Update("RJ", table.ReferenceMonth, [0m], []);
        await context.SaveChangesAsync(CancellationToken.None);
        context.ChangeTracker.Clear();

        PriceTable reloaded = (await repository.GetByCompanyIdAsync(table.CompanyId, CancellationToken.None))!;
        reloaded.RestoreItems(await repository.GetDeletedItemsAsync(reloaded.Id, [productId], CancellationToken.None));
        reloaded.Update("RJ", reloaded.ReferenceMonth, [0m], [entry with { FullLoadPrice = 8m }]);
        await context.SaveChangesAsync(CancellationToken.None);

        PriceTableItem item = (await context.PriceTableItems.IgnoreQueryFilters().ToListAsync()).Single();
        item.Id.Should().Be(itemId);
        item.IsDeleted.Should().BeFalse();
        item.FullLoadPrice.Should().Be(8m);
    }
}
