using Memo.Domain.Common;
using Memo.Domain.Entities;

namespace Memo.Domain.IRepositories;

public interface ISaleRepository
{
    /// <summary>Vendas com data no intervalo, incluindo os extremos; sem data, o lado fica aberto.</summary>
    Task<PagedList<Sale>> GetPagedAsync(int page, int pageSize, DateOnly? from, DateOnly? to, CancellationToken ct);
    /// <summary>Anos que têm venda, sem repetição.</summary>
    Task<IReadOnlyList<int>> GetYearsAsync(CancellationToken ct);
    Task<IReadOnlyList<Sale>> GetInvoicedWithInstallmentsAsync(CancellationToken ct);
    /// <summary>Todas as vendas, inclusive canceladas, com nota e parcelas.</summary>
    Task<IReadOnlyList<Sale>> GetAllWithBillingAsync(CancellationToken ct);
    Task<IReadOnlyList<Sale>> GetOverdueAsync(DateOnly today, CancellationToken ct);
    Task<IReadOnlyList<Sale>> GetBilledBetweenWithItemsAsync(DateOnly from, DateOnly to, CancellationToken ct);
    Task<Sale?> GetByIdAsync(Guid id, CancellationToken ct);
    Sale Add(Sale sale);
    Sale Update(Sale sale);
    Sale Delete(Sale sale);
}