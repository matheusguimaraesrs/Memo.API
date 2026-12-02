using Memo.Application.Common.CQRS;
using Memo.Application.Features.Installments.Commands.CreatePlan;
using Memo.Application.Features.Installments.Responses;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Installments.Queries.GetBySaleId;

internal sealed class GetInstallmentsBySaleIdQueryHandler(ISaleRepository repository)
    : IRequestHandler<GetInstallmentsBySaleIdQuery, IReadOnlyList<InstallmentResponse>>
{
    public async Task<IReadOnlyList<InstallmentResponse>> HandleAsync(
        GetInstallmentsBySaleIdQuery request,
        CancellationToken ct)
    {
        Sale? sale = await repository.GetByIdAsync(request.SaleId, ct);
        if (sale is null)
            throw new EntityNotFoundException<Sale>();

        return sale.Installments
            .OrderBy(installment => installment.InstallmentNumber)
            .Select(CreateInstallmentPlanCommandHandler.ToResponse)
            .ToList();
    }
}
