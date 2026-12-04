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

    public PriceTable Add(PriceTable priceTable)
    {
        context.PriceTables.Add(priceTable);
        return priceTable;
    }
}
