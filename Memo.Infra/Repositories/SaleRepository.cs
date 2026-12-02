using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.IRepositories;
using Memo.Infra.Persistence;
using Memo.Infra.Services;
using Microsoft.EntityFrameworkCore;

namespace Memo.Infra.Repositories;

internal sealed class SaleRepository(AppDbContext context, IPaginationService pagination) : ISaleRepository
{
    public async Task<PagedList<Sale>> GetPagedAsync(int page, int pageSize, CancellationToken ct)
    {
        IQueryable<Sale> query = context.Sales
            .AsNoTracking()
            .Include(sale => sale.Items)
            .OrderBy(sale => sale.CreatedAt)
            .ThenBy(sale => sale.Id);

        return await pagination.PaginateAsync(query, page, pageSize, ct);
    }

    public async Task<Sale?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return await context.Sales
            .Include(sale => sale.Items)
            .FirstOrDefaultAsync(sale => sale.Id == id, ct);
    }

    public Sale Add(Sale sale)
    {
        context.Sales.Add(sale);
        return sale;
    }

    public Sale Update(Sale sale)
    {
        context.Entry(sale).State = EntityState.Modified;
        foreach (SaleItem item in sale.Items)
            context.Entry(item).State = EntityState.Added;

        return sale;
    }

    public Sale Delete(Sale sale)
    {
        context.Sales.Remove(sale);
        return sale;
    }
}