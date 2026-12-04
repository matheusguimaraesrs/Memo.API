using Memo.Application.Common.CQRS;

namespace Memo.Application.Features.Dashboard.Commands.SaveSalesGoals;

/// <summary>Valor nulo ou zero remove a meta do ano.</summary>
public sealed record SaveSalesGoalsCommand(int Year, decimal? MonthlyAmount) : IRequest<int>;
