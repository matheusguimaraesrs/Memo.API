namespace Memo.Application.Features.Dashboard.Responses;

/// <summary>Movimento de cada mês do ano corrente.</summary>
public sealed record MonthlySalesResponse(int Year, IReadOnlyList<MonthlySalesEntry> Months);

public sealed record MonthlySalesEntry(
    int Month,
    SalesTotal Orders,
    SalesTotal Billed,
    SalesTotal Paid,
    SalesTotal Cancelled);

public sealed record SalesTotal(int Count, decimal Amount);
