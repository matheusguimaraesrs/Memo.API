namespace Memo.Application.Features.PriceTables.Responses;

public enum ImportStatus
{
    NEW,
    UPDATED,
    RESTORED,
    UNCHANGED
}

public sealed record ImportedProductResponse(
    string Code,
    string Line,
    string Name,
    decimal WeightKg,
    IReadOnlyList<decimal> TierPrices,
    decimal? FullLoadPrice,
    ImportStatus Status);

public sealed record PriceTableImportResponse(
    string Name,
    DateOnly ReferenceMonth,
    IReadOnlyList<decimal> TierStartsKg,
    IReadOnlyList<ImportedProductResponse> Products,
    IReadOnlyList<string> RemovedFromTable,
    IReadOnlyList<string> Warnings,
    bool Applied,
    decimal? FullLoadFromKg,
    bool HasFullLoad);
