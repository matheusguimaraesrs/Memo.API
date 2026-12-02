using Memo.Application.Common.CQRS;
using Memo.Application.Features.SaleItems.Responses;

namespace Memo.Application.Features.SaleItems.Queries.GetBySaleId;

public sealed record GetSaleItemsBySaleIdQuery(Guid SaleId)
    : IRequest<IReadOnlyList<SaleItemResponse>>;
