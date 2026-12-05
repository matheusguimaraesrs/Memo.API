namespace Memo.Application.Features.Dashboard.Responses;

/// <summary>Movimento de cada vendedor, mês a mês, no ano corrente. Month é o mês vigente.</summary>
public sealed record SellerPerformanceResponse(
    int Year,
    int Month,
    IReadOnlyList<SellerPerformanceEntry> Sellers);

public sealed record SellerPerformanceEntry(
    Guid Id,
    string? Name,
    IReadOnlyList<SellerMonthEntry> Months);

/// <summary>Profit é a comissão recebida no mês, pela data do pagamento.</summary>
public sealed record SellerMonthEntry(
    int Month,
    int Sales,
    decimal SalesAmount,
    decimal Profit,
    int Orders,
    int CancelledOrders);
