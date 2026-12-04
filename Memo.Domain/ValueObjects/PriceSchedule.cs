using Memo.Domain.Exceptions;

namespace Memo.Domain.ValueObjects;

/// <summary>
/// Preços de um produto: um por faixa de peso do pedido e, se a tabela usar, um para carga fechada.
/// Cada faixa começa no peso informado e vai até o início da seguinte. A última pode ter um teto:
/// a partir de <see cref="FullLoadFromKg"/> o pedido só pode ser vendido como carga fechada.
/// </summary>
public sealed class PriceSchedule
{
    public const int MaximumTiers = 10;
    private const decimal MaximumPrice = 9_999_999_999.99m;

    public IReadOnlyList<decimal> TierStartsKg { get; }
    public IReadOnlyList<decimal> TierPrices { get; }
    public decimal? FullLoadPrice { get; }
    public decimal? FullLoadFromKg { get; }

    public PriceSchedule(
        IReadOnlyList<decimal> tierStartsKg,
        IReadOnlyList<decimal> tierPrices,
        decimal? fullLoadPrice,
        decimal? fullLoadFromKg = null)
    {
        ValidateTierStarts(tierStartsKg);
        ValidateFullLoadFrom(tierStartsKg, fullLoadFromKg);
        if (tierPrices is null || tierPrices.Count != tierStartsKg.Count)
            throw new DomainException("Informe um preço para cada faixa de peso.");
        if (fullLoadFromKg is not null && fullLoadPrice is null)
            throw new DomainException("O teto só pode ser usado com carga fechada habilitada.");
        if (tierPrices.Any(price => !IsValidPrice(price)) || fullLoadPrice is { } full && !IsValidPrice(full))
            throw new DomainException("Os preços devem ser maiores que zero, com no máximo 2 casas decimais.");

        TierStartsKg = tierStartsKg.ToArray();
        TierPrices = tierPrices.ToArray();
        FullLoadPrice = fullLoadPrice;
        FullLoadFromKg = fullLoadFromKg;
    }

    public decimal PriceFor(decimal orderWeightKg, bool isFullLoad)
    {
        if (isFullLoad)
            return FullLoadPrice ??
                throw new DomainException("Há produtos sem preço de carga fechada. Desmarque \"Carga fechada\".");

        int tier = TierStartsKg.Count - 1;
        while (tier > 0 && orderWeightKg < TierStartsKg[tier])
            tier--;
        return TierPrices[tier];
    }

    public static void ValidateTierStarts(IReadOnlyList<decimal> tierStartsKg)
    {
        if (tierStartsKg is null || tierStartsKg.Count is < 1 or > MaximumTiers)
            throw new DomainException($"Informe entre 1 e {MaximumTiers} faixas de peso.");
        if (tierStartsKg[0] != 0)
            throw new DomainException("A primeira faixa de peso deve começar em 0 kg.");
        for (int index = 1; index < tierStartsKg.Count; index++)
        {
            if (tierStartsKg[index] <= tierStartsKg[index - 1] || tierStartsKg[index] > 1_000_000m)
                throw new DomainException("As faixas de peso devem estar em ordem crescente.");
        }
    }

    public static void ValidateFullLoadFrom(IReadOnlyList<decimal> tierStartsKg, decimal? fullLoadFromKg)
    {
        if (fullLoadFromKg is { } limit && (limit <= tierStartsKg[^1] || limit > 1_000_001m))
            throw new DomainException("O teto da última faixa deve ser maior que o início dela.");
    }

    private static bool IsValidPrice(decimal price) =>
        price > 0 && price <= MaximumPrice && decimal.Round(price, 2) == price;
}
