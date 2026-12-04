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
            .SelectMany(sale => sale.Installments, (sale, installment) => (Sale: sale, Installment: installment))
            .OrderBy(entry => entry.Installment.DueDate)
            .ThenBy(entry => entry.Installment.SaleId)
            .ThenBy(entry => entry.Installment.InstallmentNumber)
            .Select(entry => new SaleCashFlowEntryResponse(
                entry.Installment.SaleId,
                entry.Installment.InstallmentNumber,
                entry.Installment.DueDate,
                entry.Installment.InstallmentValue,
                entry.Sale.CommissionOf(entry.Installment),
                entry.Installment.IsPaid,
                entry.Installment.PaidAt))
            .ToArray();
    }
}
