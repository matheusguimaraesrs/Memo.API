using Memo.Domain.Entities;
using Memo.Domain.IRepositories;
using Memo.Infra.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Memo.Infra.Repositories;

internal sealed class PriceTableRepository(AppDbContext context) : IPriceTableRepository
{
    public Task<PriceTable?> GetByCompanyIdAsync(Guid companyId, CancellationToken ct) =>
        context.PriceTables
            .Include(table => table.Items)
            .FirstOrDefaultAsync(table => table.CompanyId == companyId, ct);

    public async Task<IReadOnlyList<PriceTableItem>> GetDeletedItemsAsync(
        Guid priceTableId,
        IReadOnlyCollection<Guid> productIds,
        CancellationToken ct)
    {
        if (productIds.Count == 0)
            return [];

        // Escolhe os registros sem rastreá-los, para o EF não anexar os demais à tabela.
        var candidates = await context.PriceTableItems
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(item => item.IsDeleted && item.PriceTableId == priceTableId && productIds.Contains(item.ProductId))
            .Select(item => new { item.Id, item.ProductId, item.DeletedAt })
            .ToListAsync(ct);
        Guid[] latestIds = candidates
            .GroupBy(item => item.ProductId)
            .Select(group => group.OrderByDescending(item => item.DeletedAt).First().Id)
            .ToArray();

        return await context.PriceTableItems
            .IgnoreQueryFilters()
            .Where(item => latestIds.Contains(item.Id))
            .ToListAsync(ct);
    }

    public PriceTable Add(PriceTable priceTable)
    {
        context.PriceTables.Add(priceTable);
        return priceTable;
    }
}
