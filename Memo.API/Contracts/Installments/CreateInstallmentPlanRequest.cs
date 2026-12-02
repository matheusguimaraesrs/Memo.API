namespace Memo.API.Contracts.Installments;

/// <summary>Condições de pagamento do pedido; os recebíveis são gerados no faturamento.</summary>
public sealed record CreateInstallmentPlanRequest(
    int InstallmentCount,
    DateOnly? FirstInstallmentDueDate,
    int InstallmentIntervalDays,
    DateOnly? CashDueDate = null);
