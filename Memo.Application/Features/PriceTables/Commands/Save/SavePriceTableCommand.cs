using Memo.Application.Common.CQRS;

namespace Memo.Application.Features.PriceTables.Commands.Save;

/// <summary>Cria ou substitui a tabela de preços de uma empresa.</summary>
public sealed record SavePriceTableCommand(
    Guid CompanyId,
    string Name,
    DateOnly ReferenceMonth,
    IReadOnlyList<decimal> TierStartsKg,
    IReadOnlyList<PriceTableItemInput> Items,
    decimal? FullLoadFromKg = null,
    bool HasFullLoad = true) : IRequest<Guid>;

public sealed record PriceTableItemInput(
    Guid ProductId,
    IReadOnlyList<decimal> TierPrices,
    decimal? FullLoadPrice);
