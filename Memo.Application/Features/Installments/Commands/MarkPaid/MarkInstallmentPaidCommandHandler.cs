using Memo.Application.Common.CQRS;
using Memo.Application.Features.Installments.Commands.CreatePlan;
using Memo.Application.Features.Installments.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Installments.Commands.MarkPaid;

internal sealed class MarkInstallmentPaidCommandHandler(
    IInstallmentRepository repository,
    IUnitOfWork unitOfWork) : IRequestHandler<MarkInstallmentPaidCommand, InstallmentResponse>
{
    public async Task<InstallmentResponse> HandleAsync(
        MarkInstallmentPaidCommand request,
        CancellationToken ct)
    {
        Installment? installment = await repository.GetByIdAsync(request.InstallmentId, ct);
        if (installment is null)
            throw new EntityNotFoundException<Installment>();

        installment.MarkAsPaid(DateTimeOffset.UtcNow);
        repository.Update(installment);
        await unitOfWork.SaveChangesAsync(ct);

        return CreateInstallmentPlanCommandHandler.ToResponse(installment);
    }
}
