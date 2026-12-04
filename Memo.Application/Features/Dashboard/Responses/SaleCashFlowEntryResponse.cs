namespace Memo.Application.Features.Dashboard.Responses;

/// <summary>Represents a billed installment and its payment state for dashboard charts.</summary>
public sealed record SaleCashFlowEntryResponse(
    Guid SaleId,
    int InstallmentNumber,
    DateOnly DueDate,
    decimal Amount,
    decimal Commission,
    bool IsPaid,
    DateTimeOffset? PaidAt);
