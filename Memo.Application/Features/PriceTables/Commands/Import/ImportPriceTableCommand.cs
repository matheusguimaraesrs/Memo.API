using Memo.Application.Common.CQRS;
using Memo.Application.Features.PriceTables.Responses;

namespace Memo.Application.Features.PriceTables.Commands.Import;

/// <summary>
/// Importa produtos e preços de um PDF para a empresa. Com <paramref name="Apply"/> falso,
/// apenas devolve a prévia do que seria feito.
/// </summary>
public sealed record ImportPriceTableCommand(Guid CompanyId, byte[] Content, bool Apply)
    : IRequest<PriceTableImportResponse>;
