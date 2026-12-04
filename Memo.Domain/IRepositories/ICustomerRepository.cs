using Memo.Domain.Common;
using Memo.Domain.Entities;

namespace Memo.Domain.IRepositories;

public interface ICustomerRepository
{
    Task<PagedList<Customer>> GetPagedAsync(int page, int pageSize, CancellationToken ct);
    Task<IReadOnlyList<Customer>> GetAllAsync(CancellationToken ct);
    Task<IReadOnlyList<Customer>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task<Customer?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Customer?> GetDeletedByCnpjAsync(string cnpj, CancellationToken ct);
    Customer Add(Customer customer);
    Customer Update(Customer customer);
}