using Memo.Application.Common.CQRS;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Installments.Commands.DeletePlan;

internal sealed class DeleteInstallmentPlanCommandHandler(
    ISaleRepository saleRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<DeleteInstallmentPlanCommand, Guid>
{
    public async Task<Guid> HandleAsync(DeleteInstallmentPlanCommand request, CancellationToken ct)
    {
        Sale? sale = await saleRepository.GetByIdAsync(request.SaleId, ct);
        if (sale is null)
            throw new EntityNotFoundException<Sale>();

        sale.RemoveInstallmentPlan(request.CashDueDate);
        saleRepository.Update(sale);
        await unitOfWork.SaveChangesAsync(ct);
        return sale.Id;
    }
}
