namespace Memo.Application.Features.Dashboard.Responses;

public sealed record SellerPerformanceResponse(
    int Year,
    int Month,
    IReadOnlyList<SellerPerformanceEntry> Sellers);

public sealed record SellerPerformanceEntry(
    Guid Id,
    string? Name,
    int Sales,
    decimal SalesAmount,
    int Orders,
    int CancelledOrders);
