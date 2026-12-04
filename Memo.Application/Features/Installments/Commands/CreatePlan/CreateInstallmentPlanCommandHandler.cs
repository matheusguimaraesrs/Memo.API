using Memo.Application.Common.CQRS;
using Memo.Application.Features.Installments.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Installments.Commands.CreatePlan;

internal sealed class CreateInstallmentPlanCommandHandler(
    ISaleRepository saleRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateInstallmentPlanCommand, IReadOnlyList<InstallmentResponse>>
{
    public async Task<IReadOnlyList<InstallmentResponse>> HandleAsync(
        CreateInstallmentPlanCommand request,
        CancellationToken ct)
    {
        Sale? sale = await saleRepository.GetByIdAsync(request.SaleId, ct);
        if (sale is null)
            throw new EntityNotFoundException<Sale>();

        sale.ConfigurePaymentTerms(
            request.InstallmentCount,
            request.FirstInstallmentDueDate,
            request.InstallmentIntervalDays,
            request.CashDueDate,
            sale.Invoice?.BillingDate);
        saleRepository.Update(sale);
        await unitOfWork.SaveChangesAsync(ct);

        return sale.Installments.Select(ToResponse).ToList();
    }

    internal static InstallmentResponse ToResponse(Installment installment) => new(
        installment.Id,
        installment.SaleId,
        installment.InstallmentNumber,
        installment.DueDate,
        installment.InstallmentValue,
        installment.IsPaid,
        installment.PaidAt);
}
