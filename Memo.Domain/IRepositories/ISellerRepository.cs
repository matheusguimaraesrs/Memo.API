using Memo.Domain.Common;
using Memo.Domain.Entities;

namespace Memo.Domain.IRepositories;

public interface ISellerRepository
{
    Task<PagedList<Seller>> GetPagedAsync(int page, int pageSize, CancellationToken ct);
    Task<Seller?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Seller?> GetByIdIncludingDeletedAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Seller>> GetByIdsIncludingDeletedAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task<Seller?> GetDeletedByLoginAsync(string login, CancellationToken ct);
    Seller Add(Seller seller);
    Seller Update(Seller seller);
    Seller Delete(Seller seller);
}
