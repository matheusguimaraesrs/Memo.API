namespace Memo.Application.Features.Invoices.Responses;

/// <summary>Nota fiscal registrada para um pedido.</summary>
public sealed record InvoiceResponse(
    Guid Id,
    Guid SaleId,
    string InvoiceNumber,
    DateOnly BillingDate);
