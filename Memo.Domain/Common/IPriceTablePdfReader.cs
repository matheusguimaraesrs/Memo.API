namespace Memo.Domain.Common;

public sealed record ImportedProduct(
    string Code,
    string Line,
    string Name,
    decimal WeightKg,
    IReadOnlyList<decimal> TierPrices,
    decimal? FullLoadPrice);

public sealed record ImportedPriceTable(
    string Name,
    DateOnly ReferenceMonth,
    IReadOnlyList<decimal> TierStartsKg,
    IReadOnlyList<ImportedProduct> Products,
    IReadOnlyList<string> Warnings,
    decimal? FullLoadFromKg = null)
{
    public bool HasFullLoad => Products.Any(product => product.FullLoadPrice is not null);
}

public interface IPriceTablePdfReader
{
    /// <summary>Lê uma tabela de preços em PDF. Lança DomainException se o layout não for reconhecido.</summary>
    ImportedPriceTable Read(byte[] content);
}
