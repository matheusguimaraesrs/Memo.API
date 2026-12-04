using Memo.Domain.Common;
using Memo.Domain.Entities;

namespace Memo.Domain.IRepositories;

public interface IProductRepository
{
    Task<PagedList<Product>> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        Guid? companyId,
        string? line,
        CancellationToken ct);
    Task<IReadOnlyList<string>> GetLinesAsync(Guid? companyId, CancellationToken ct);
    Task<IReadOnlyList<Product>> GetByIdsIncludingDeletedAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task<Product?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Product>> GetByCompanyIdAsync(Guid companyId, CancellationToken ct);
    Task<bool> CodeExistsAsync(Guid companyId, string code, Guid? ignoredProductId, CancellationToken ct);
    Task<Product?> GetDeletedByCodeAsync(Guid companyId, string code, CancellationToken ct);
    Product Add(Product product);
    Product Update(Product product);
    Product Delete(Product product);
}