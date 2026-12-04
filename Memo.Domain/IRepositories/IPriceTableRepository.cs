using Memo.Domain.Entities;

namespace Memo.Domain.IRepositories;

public interface IPriceTableRepository
{
    Task<PriceTable?> GetByCompanyIdAsync(Guid companyId, CancellationToken ct);
    PriceTable Add(PriceTable priceTable);
}
