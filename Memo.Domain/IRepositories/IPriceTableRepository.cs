using Memo.Domain.Entities;

namespace Memo.Domain.IRepositories;

public interface IPriceTableRepository
{
    Task<PriceTable?> GetByCompanyIdAsync(Guid companyId, CancellationToken ct);
    /// <summary>A exclusão mais recente de cada produto informado na tabela.</summary>
    Task<IReadOnlyList<PriceTableItem>> GetDeletedItemsAsync(
        Guid priceTableId,
        IReadOnlyCollection<Guid> productIds,
        CancellationToken ct);
    PriceTable Add(PriceTable priceTable);
}
