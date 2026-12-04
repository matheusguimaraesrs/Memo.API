namespace Memo.Application.Features.PriceTables.Responses;

public sealed record PriceTableResponse(
    Guid Id,
    Guid CompanyId,
    string Name,
    DateOnly ReferenceMonth,
    IReadOnlyList<decimal> TierStartsKg,
    IReadOnlyList<PriceTableItemResponse> Items,
    decimal? FullLoadFromKg,
    bool HasFullLoad);

public sealed record PriceTableItemResponse(
    Guid ProductId,
    IReadOnlyList<decimal> TierPrices,
    decimal? FullLoadPrice);
