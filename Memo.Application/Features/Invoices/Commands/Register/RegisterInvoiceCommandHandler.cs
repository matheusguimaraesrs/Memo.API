using Memo.Application.Common.CQRS;
using Memo.Application.Features.Invoices.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Invoices.Commands.Register;

internal sealed class RegisterInvoiceCommandHandler(
    ISaleRepository saleRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<RegisterInvoiceCommand, InvoiceResponse>
{
    public async Task<InvoiceResponse> HandleAsync(RegisterInvoiceCommand request, CancellationToken ct)
    {
        Sale? sale = await saleRepository.GetByIdAsync(request.SaleId, ct);
        if (sale is null)
            throw new EntityNotFoundException<Sale>();

        Invoice invoice = sale.RegisterInvoice(request.InvoiceNumber, request.BillingDate);
        saleRepository.Update(sale);
        await unitOfWork.SaveChangesAsync(ct);

        return new InvoiceResponse(invoice.Id, invoice.SaleId, invoice.InvoiceNumber, invoice.BillingDate);
    }
}
