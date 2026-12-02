using Memo.Application.Common.CQRS;
using Memo.Application.Features.Installments.Commands.CreatePlan;
using Memo.Application.Features.Installments.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Installments.Commands.MarkUnpaid;

internal sealed class UnmarkInstallmentPaidCommandHandler(
    IInstallmentRepository repository,
    IUnitOfWork unitOfWork) : IRequestHandler<UnmarkInstallmentPaidCommand, InstallmentResponse>
{
    public async Task<InstallmentResponse> HandleAsync(
        UnmarkInstallmentPaidCommand request,
        CancellationToken ct)
    {
        Installment? installment = await repository.GetByIdAsync(request.InstallmentId, ct);
        if (installment is null)
            throw new EntityNotFoundException<Installment>();

        installment.MarkAsUnpaid();
        repository.Update(installment);
        await unitOfWork.SaveChangesAsync(ct);

        return CreateInstallmentPlanCommandHandler.ToResponse(installment);
    }
}
