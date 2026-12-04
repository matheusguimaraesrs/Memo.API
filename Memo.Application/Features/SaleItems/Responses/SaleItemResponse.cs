namespace Memo.Application.Features.SaleItems.Responses;

public sealed record SaleItemResponse(
    Guid Id,
    Guid ProductId,
    int Quantity,
    decimal UnitPrice,
    string ProductCode,
    string ProductLine,
    string ProductName,
    decimal UnitWeightKg,
    IReadOnlyList<decimal> TierStartsKg,
    IReadOnlyList<decimal> TierPrices,
    decimal? FullLoadPrice,
    decimal? FullLoadFromKg = null);
