namespace Memo.Application.Features.Dashboard.Responses;

/// <summary>Acumulado do ano até hoje, ao lado do mesmo período do ano anterior.</summary>
public sealed record SalesPerformanceResponse(
    int Year,
    decimal Revenue,
    decimal PreviousRevenue,
    int Orders,
    int PreviousOrders,
    decimal MonthlyOrderAverage,
    int CancelledOrders,
    int PreviousCancelledOrders,
    decimal MonthlyCancelledAverage);
