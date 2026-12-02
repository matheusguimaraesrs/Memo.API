using Memo.Domain.Entities;
using Memo.Domain.IRepositories;
using Memo.Infra.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Memo.Infra.Repositories;

internal sealed class InstallmentRepository(AppDbContext context) : IInstallmentRepository
{
    public Task<Installment?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.Installments.FirstOrDefaultAsync(installment => installment.Id == id, ct);

    public Installment Update(Installment installment)
    {
        context.Entry(installment).State = EntityState.Modified;
        return installment;
    }
}
