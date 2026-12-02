namespace Memo.Application.Features.Installments.Responses;

/// <summary>Parcela de venda retornada pela API.</summary>
public sealed record InstallmentResponse(
    Guid Id,
    Guid SaleId,
    int InstallmentNumber,
    DateOnly DueDate,
    decimal InstallmentValue,
    bool IsPaid,
    DateTimeOffset? PaidAt);
