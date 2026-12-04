namespace Memo.Application.Features.Dashboard.Responses;

public sealed record SalesRankingsResponse(
    int Year,
    IReadOnlyList<RevenueShareResponse> Companies,
    IReadOnlyList<RevenueShareResponse> Customers,
    IReadOnlyList<ProductRankingResponse> Products);

/// <param name="Share">Participação de 0 a 1.</param>
public sealed record RevenueShareResponse(Guid Id, string? Name, decimal Amount, decimal Share);

public sealed record ProductRankingResponse(Guid Id, string? Name, int Units, decimal Amount);
