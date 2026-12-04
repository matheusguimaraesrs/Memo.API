using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.IRepositories;
using Memo.Infra.Persistence;
using Memo.Infra.Services;
using Microsoft.EntityFrameworkCore;

namespace Memo.Infra.Repositories;

internal sealed class SaleRepository(AppDbContext context, IPaginationService pagination) : ISaleRepository
{
    public async Task<PagedList<Sale>> GetPagedAsync(
        int page,
        int pageSize,
        DateOnly? from,
        DateOnly? to,
        CancellationToken ct)
    {
        IQueryable<Sale> query = context.Sales
            .AsNoTracking()
            .Include(sale => sale.Invoice)
            .Include(sale => sale.Installments);

        if (from.HasValue)
        {
            DateTime start = from.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(sale => sale.SaleDate >= start);
        }

        if (to.HasValue)
        {
            DateTime end = to.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            query = query.Where(sale => sale.SaleDate <= end);
        }

        query = query
            .OrderBy(sale => sale.CreatedAt)
            .ThenBy(sale => sale.Id);

        return await pagination.PaginateAsync(query, page, pageSize, ct);
    }

    public async Task<IReadOnlyList<int>> GetYearsAsync(CancellationToken ct) =>
        await context.Sales.Select(sale => sale.SaleDate.Year).Distinct().ToListAsync(ct);

    public async Task<IReadOnlyList<Sale>> GetInvoicedWithInstallmentsAsync(CancellationToken ct) =>
        await context.Sales
            .AsNoTracking()
            .Where(sale => sale.Invoice != null && sale.CancelledAt == null)
            .Include(sale => sale.Installments)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Sale>> GetAllWithBillingAsync(CancellationToken ct) =>
        await context.Sales
            .AsNoTracking()
            .Include(sale => sale.Invoice)
            .Include(sale => sale.Installments)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Sale>> GetOverdueAsync(DateOnly today, CancellationToken ct) =>
        await context.Sales
            .AsNoTracking()
            .Where(sale => sale.Invoice != null &&
                sale.Installments.Any(installment => installment.PaidAt == null && installment.DueDate < today))
            .Include(sale => sale.Invoice)
            .Include(sale => sale.Installments)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Sale>> GetBilledBetweenWithItemsAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken ct) =>
        await context.Sales
            .AsNoTracking()
            .Where(sale => sale.Invoice != null && sale.CancelledAt == null &&
                sale.Invoice.BillingDate >= from && sale.Invoice.BillingDate <= to)
            .Include(sale => sale.Items)
            .ToListAsync(ct);

    public async Task<Sale?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return await context.Sales
            .Include(sale => sale.Items)
            .Include(sale => sale.Installments)
            .Include(sale => sale.Invoice)
            .FirstOrDefaultAsync(sale => sale.Id == id, ct);
    }

    public Sale Add(Sale sale)
    {
        context.Sales.Add(sale);
        return sale;
    }

    public Sale Update(Sale sale)
    {
        if (context.Entry(sale).State == EntityState.Detached)
        {
            SaleItem[] detachedItems = sale.Items.ToArray();
            Installment[] detachedInstallments = sale.Installments.ToArray();
            Invoice? detachedInvoice = sale.Invoice;

            context.Entry(sale).State = EntityState.Modified;
            foreach (SaleItem item in detachedItems)
                context.Entry(item).State = EntityState.Added;
            foreach (Installment installment in detachedInstallments)
                context.Entry(installment).State = EntityState.Added;
            if (detachedInvoice is not null)
                context.Entry(detachedInvoice).State = EntityState.Added;
        }
        else
        {
            context.ChangeTracker.DetectChanges();
        }

        return sale;
    }

    public Sale Delete(Sale sale)
    {
        context.Sales.Remove(sale);
        return sale;
    }
}