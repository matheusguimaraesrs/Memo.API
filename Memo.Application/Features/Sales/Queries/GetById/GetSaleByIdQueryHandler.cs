using Memo.Application.Common.CQRS;
using Memo.Application.Features.Invoices.Responses;
using Memo.Application.Features.Sales.Responses;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Sales.Queries.GetById;

internal sealed class GetSaleByIdQueryHandler(ISaleRepository repository)
    : IRequestHandler<GetSaleByIdQuery, SaleResponse>
{
    public async Task<SaleResponse> HandleAsync(GetSaleByIdQuery request, CancellationToken ct)
    {
        Sale? sale = await repository.GetByIdAsync(request.Id, ct);
        if (sale is null)
            throw new EntityNotFoundException<Sale>();

        return new SaleResponse(
            sale.Id,
            sale.CustomerId,
            sale.CompanyId,
            sale.SellerId,
            sale.SaleDate,
            sale.TypeSale,
            sale.Amount,
            sale.Commission,
            sale.InstallmentCount,
            sale.FirstInstallmentDueDate,
            sale.InstallmentIntervalDays,
            sale.CashDueDate,
            sale.Invoice is null
                ? null
                : new InvoiceResponse(
                    sale.Invoice.Id,
                    sale.Invoice.SaleId,
                    sale.Invoice.InvoiceNumber,
                    sale.Invoice.BillingDate),
            sale.IsOverdue,
            sale.IsPartiallyPaid,
            sale.IsPaid,
            sale.IsFullLoad,
            sale.TotalWeightKg,
            sale.IsCancelled);
    }
}
