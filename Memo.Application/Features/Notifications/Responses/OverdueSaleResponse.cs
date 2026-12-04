namespace Memo.Application.Features.Notifications.Responses;

public sealed record OverdueSaleResponse(
    Guid SaleId,
    string? CustomerName,
    string InvoiceNumber,
    decimal OverdueAmount,
    int OverdueInstallments,
    DateOnly OldestDueDate,
    int DaysOverdue);
