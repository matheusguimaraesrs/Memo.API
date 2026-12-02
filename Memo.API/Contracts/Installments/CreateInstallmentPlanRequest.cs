namespace Memo.API.Contracts.Installments;

/// <summary>Condições de pagamento calculadas após o faturamento do pedido.</summary>
public sealed record CreateInstallmentPlanRequest(
    int InstallmentCount,
    int FirstInstallmentDaysAfterBilling,
    int InstallmentIntervalDays,
    DateOnly? CashDueDate = null);
