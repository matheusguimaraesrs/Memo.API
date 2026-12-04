using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;

namespace Memo.Domain.IRepositories;

public interface IOrderRepository
{
    /// <summary>Pedidos com data no intervalo, incluindo os extremos; sem data, o lado fica aberto.</summary>
    Task<PagedList<Order>> GetPagedAsync(
        int page, int pageSize, OrderStatus? status, DateOnly? from, DateOnly? to, CancellationToken ct);
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Order?> GetBySaleIdAsync(Guid saleId, CancellationToken ct);
    /// <summary>Pedidos não cancelados com data no intervalo, incluindo os extremos.</summary>
    Task<int> CountPlacedBetweenAsync(DateOnly from, DateOnly to, CancellationToken ct);
    /// <summary>Pedidos cancelados com data no intervalo, incluindo os extremos.</summary>
    Task<int> CountCancelledBetweenAsync(DateOnly from, DateOnly to, CancellationToken ct);
    /// <summary>Todos os pedidos, sem itens, para os indicadores.</summary>
    Task<IReadOnlyList<Order>> GetAllAsync(CancellationToken ct);
    /// <summary>Anos que têm pedido, sem repetição.</summary>
    Task<IReadOnlyList<int>> GetYearsAsync(CancellationToken ct);
    Order Add(Order order);
}
