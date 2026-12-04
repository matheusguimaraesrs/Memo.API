using Memo.Application.Common.CQRS;
using Memo.Application.Features.PriceTables.Responses;

namespace Memo.Application.Features.PriceTables.Commands.Import;

/// <summary>
/// Importa produtos e preços de um PDF para a empresa. Com <paramref name="Apply"/> falso,
/// apenas devolve a prévia do que seria feito. Os códigos em <paramref name="ExcludedCodes"/> não são importados,
/// salvo os de produtos já cadastrados, que são sempre atualizados.
/// </summary>
public sealed record ImportPriceTableCommand(
    Guid CompanyId,
    byte[] Content,
    bool Apply,
    IReadOnlyCollection<string>? ExcludedCodes = null) : IRequest<PriceTableImportResponse>;
