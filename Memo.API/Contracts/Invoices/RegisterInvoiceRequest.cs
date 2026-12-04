namespace Memo.API.Contracts.Invoices;

/// <summary>Dados da nota fiscal emitida externamente para o pedido.</summary>
public sealed record RegisterInvoiceRequest(
    string InvoiceNumber,
    DateOnly BillingDate);
