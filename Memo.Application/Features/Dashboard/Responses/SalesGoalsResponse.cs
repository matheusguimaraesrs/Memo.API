namespace Memo.Application.Features.Dashboard.Responses;

/// <summary>Metas do ano corrente e o que já foi recebido no mês e no ano.</summary>
public sealed record SalesGoalsResponse(
    int Year,
    int Month,
    int Day,
    int DaysInMonth,
    decimal? MonthGoal,
    decimal MonthAchieved,
    decimal? YearGoal,
    decimal YearAchieved);
