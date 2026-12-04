using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;
using Memo.Infra.Persistence;
using Memo.Infra.Services;
using Microsoft.EntityFrameworkCore;

namespace Memo.Infra.Repositories;

internal sealed class OrderRepository(AppDbContext context, IPaginationService pagination) : IOrderRepository
{
    public async Task<PagedList<Order>> GetPagedAsync(
        int page,
        int pageSize,
        OrderStatus? status,
        DateOnly? from,
        DateOnly? to,
        CancellationToken ct)
    {
        IQueryable<Order> query = context.Orders
            .AsNoTracking()
            .Include(order => order.Items);

        if (status.HasValue)
            query = query.Where(order => order.Status == status.Value);

        if (from.HasValue)
        {
            DateTime start = from.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(order => order.OrderDate >= start);
        }

        if (to.HasValue)
        {
            DateTime end = to.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            query = query.Where(order => order.OrderDate <= end);
        }

        query = query
            .OrderByDescending(order => order.CreatedAt)
            .ThenBy(order => order.Id);

        return await pagination.PaginateAsync(query, page, pageSize, ct);
    }

    public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.Orders
            .Include(order => order.Items)
            .FirstOrDefaultAsync(order => order.Id == id, ct);

    public Task<Order?> GetBySaleIdAsync(Guid saleId, CancellationToken ct) =>
        context.Orders
            .Include(order => order.Items)
            .FirstOrDefaultAsync(order => order.SaleId == saleId, ct);

    public Task<int> CountPlacedBetweenAsync(DateOnly from, DateOnly to, CancellationToken ct) =>
        OrderedBetween(from, to).CountAsync(order => order.Status != OrderStatus.CANCELLED, ct);

    public Task<int> CountCancelledBetweenAsync(DateOnly from, DateOnly to, CancellationToken ct) =>
        OrderedBetween(from, to).CountAsync(order => order.Status == OrderStatus.CANCELLED, ct);

    private IQueryable<Order> OrderedBetween(DateOnly from, DateOnly to)
    {
        DateTime start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        DateTime end = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        return context.Orders.Where(order => order.OrderDate >= start && order.OrderDate < end);
    }

    public async Task<IReadOnlyList<Order>> GetAllAsync(CancellationToken ct) =>
        await context.Orders.AsNoTracking().ToListAsync(ct);

    public async Task<IReadOnlyList<int>> GetYearsAsync(CancellationToken ct) =>
        await context.Orders.Select(order => order.OrderDate.Year).Distinct().ToListAsync(ct);

    public Order Add(Order order)
    {
        context.Orders.Add(order);
        return order;
    }
}
