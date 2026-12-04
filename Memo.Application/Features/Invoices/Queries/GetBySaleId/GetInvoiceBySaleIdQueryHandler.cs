using Memo.Application.Common.CQRS;
using Memo.Application.Features.Invoices.Responses;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Invoices.Queries.GetBySaleId;

internal sealed class GetInvoiceBySaleIdQueryHandler(ISaleRepository saleRepository)
    : IRequestHandler<GetInvoiceBySaleIdQuery, InvoiceResponse>
{
    public async Task<InvoiceResponse> HandleAsync(GetInvoiceBySaleIdQuery request, CancellationToken ct)
    {
        Sale? sale = await saleRepository.GetByIdAsync(request.SaleId, ct);
        if (sale is null)
            throw new EntityNotFoundException<Sale>();
        if (sale.Invoice is null)
            throw new EntityNotFoundException<Invoice>();

        return new InvoiceResponse(
            sale.Invoice.Id,
            sale.Invoice.SaleId,
            sale.Invoice.InvoiceNumber,
            sale.Invoice.BillingDate);
    }
}
