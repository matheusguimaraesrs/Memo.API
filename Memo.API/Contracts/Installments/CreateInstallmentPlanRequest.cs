namespace Memo.API.Contracts.Installments;

/// <summary>Dados necessários para gerar as parcelas mensais de uma venda.</summary>
public sealed record CreateInstallmentPlanRequest(
    int InstallmentCount,
    DateOnly FirstDueDate);
