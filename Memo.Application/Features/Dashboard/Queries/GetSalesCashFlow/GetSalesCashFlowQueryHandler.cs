using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Responses;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Dashboard.Queries.GetSalesCashFlow;

internal sealed class GetSalesCashFlowQueryHandler(ISaleRepository saleRepository)
    : IRequestHandler<GetSalesCashFlowQuery, IReadOnlyList<SaleCashFlowEntryResponse>>
{
    public async Task<IReadOnlyList<SaleCashFlowEntryResponse>> HandleAsync(
        GetSalesCashFlowQuery request,
        CancellationToken ct)
    {
        var sales = await saleRepository.GetInvoicedWithInstallmentsAsync(ct);
        return sales
            .SelectMany(sale => sale.Installments)
            .OrderBy(installment => installment.DueDate)
            .ThenBy(installment => installment.SaleId)
            .ThenBy(installment => installment.InstallmentNumber)
            .Select(installment => new SaleCashFlowEntryResponse(
                installment.SaleId,
                installment.InstallmentNumber,
                installment.DueDate,
                installment.InstallmentValue,
                installment.IsPaid,
                installment.PaidAt))
            .ToArray();
    }
}
