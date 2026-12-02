using Memo.Application.Common.CQRS;
using Memo.Application.Features.Invoices.Responses;

namespace Memo.Application.Features.Invoices.Queries.GetBySaleId;

/// <summary>Obtém a nota fiscal registrada para um pedido.</summary>
public sealed record GetInvoiceBySaleIdQuery(Guid SaleId) : IRequest<InvoiceResponse>;
