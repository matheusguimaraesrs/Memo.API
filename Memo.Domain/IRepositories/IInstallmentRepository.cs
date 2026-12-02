using Memo.Domain.Entities;

namespace Memo.Domain.IRepositories;

public interface IInstallmentRepository
{
    Task<Installment?> GetByIdAsync(Guid id, CancellationToken ct);
    Installment Update(Installment installment);
}
