using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;

namespace Memo.Domain.IRepositories;

public interface IOrderRepository
{
    Task<PagedList<Order>> GetPagedAsync(int page, int pageSize, OrderStatus? status, CancellationToken ct);
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Order?> GetBySaleIdAsync(Guid saleId, CancellationToken ct);
    /// <summary>Pedidos não cancelados com data no intervalo, incluindo os extremos.</summary>
    Task<int> CountPlacedBetweenAsync(DateOnly from, DateOnly to, CancellationToken ct);
    /// <summary>Pedidos cancelados com data no intervalo, incluindo os extremos.</summary>
    Task<int> CountCancelledBetweenAsync(DateOnly from, DateOnly to, CancellationToken ct);
    /// <summary>Todos os pedidos, sem itens, para os indicadores.</summary>
    Task<IReadOnlyList<Order>> GetAllAsync(CancellationToken ct);
    Order Add(Order order);
}
