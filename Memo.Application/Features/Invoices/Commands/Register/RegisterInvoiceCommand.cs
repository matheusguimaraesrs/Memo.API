using Memo.Application.Common.CQRS;
using Memo.Application.Features.Invoices.Responses;

namespace Memo.Application.Features.Invoices.Commands.Register;

/// <summary>Registra a nota fiscal emitida para um pedido.</summary>
public sealed record RegisterInvoiceCommand(
    Guid SaleId,
    string InvoiceNumber,
    DateOnly BillingDate) : IRequest<InvoiceResponse>;
