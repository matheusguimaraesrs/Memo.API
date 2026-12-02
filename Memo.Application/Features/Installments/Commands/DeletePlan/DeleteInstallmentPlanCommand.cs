using Memo.Application.Common.CQRS;

namespace Memo.Application.Features.Installments.Commands.DeletePlan;

public sealed record DeleteInstallmentPlanCommand(Guid SaleId, DateOnly CashDueDate) : IRequest<Guid>;
