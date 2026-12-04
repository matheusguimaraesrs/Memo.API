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
        CancellationToken ct)
    {
        IQueryable<Order> query = context.Orders
            .AsNoTracking()
            .Include(order => order.Items);

        if (status.HasValue)
            query = query.Where(order => order.Status == status.Value);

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

    public Task<int> CountPlacedBetweenAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        DateTime start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        DateTime end = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        return context.Orders.CountAsync(
            order => order.Status != OrderStatus.CANCELLED &&
                order.OrderDate >= start && order.OrderDate < end,
            ct);
    }

    public Order Add(Order order)
    {
        context.Orders.Add(order);
        return order;
    }
}
