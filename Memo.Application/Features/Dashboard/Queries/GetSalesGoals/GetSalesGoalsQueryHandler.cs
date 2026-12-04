using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Dashboard.Queries.GetSalesGoals;

internal sealed class GetSalesGoalsQueryHandler(
    ISalesGoalRepository goalRepository,
    ISaleRepository saleRepository)
    : IRequestHandler<GetSalesGoalsQuery, SalesGoalsResponse>
{
    public async Task<SalesGoalsResponse> HandleAsync(GetSalesGoalsQuery request, CancellationToken ct)
    {
        DateOnly today = BusinessCalendar.Today;
        SalesGoal? goal = await goalRepository.GetByYearAsync(today.Year, ct);
        IReadOnlyList<Sale> sales = await saleRepository.GetInvoicedWithInstallmentsAsync(ct);

        return new SalesGoalsResponse(
            today.Year,
            today.Month,
            today.Day,
            DateTime.DaysInMonth(today.Year, today.Month),
            goal?.MonthlyAmount,
            PaidCommission.Between(sales, new DateOnly(today.Year, today.Month, 1), today),
            goal?.YearlyAmount,
            PaidCommission.Between(sales, new DateOnly(today.Year, 1, 1), today));
    }
}
