using Memo.Application.Common.CQRS;
using Memo.Application.Features.Installments.Responses;

namespace Memo.Application.Features.Installments.Commands.CreatePlan;

/// <summary>Dados para criar o plano de parcelas de uma venda.</summary>
public sealed record CreateInstallmentPlanCommand(
    Guid SaleId,
    int InstallmentCount,
    int FirstInstallmentDaysAfterBilling,
    int InstallmentIntervalDays,
    DateOnly? CashDueDate = null) : IRequest<IReadOnlyList<InstallmentResponse>>;
