using Memo.Application.Common.CQRS;
using Memo.Application.Features.SaleItems.Responses;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.SaleItems.Queries.GetBySaleId;

internal sealed class GetSaleItemsBySaleIdQueryHandler(ISaleRepository repository)
    : IRequestHandler<GetSaleItemsBySaleIdQuery, IReadOnlyList<SaleItemResponse>>
{
    public async Task<IReadOnlyList<SaleItemResponse>> HandleAsync(
        GetSaleItemsBySaleIdQuery request,
        CancellationToken ct)
    {
        Sale? sale = await repository.GetByIdAsync(request.SaleId, ct);
        if (sale is null)
            throw new EntityNotFoundException<Sale>();

        return sale.Items
            .Select(item => new SaleItemResponse(
                item.Id,
                item.ProductId,
                item.Quantity,
                item.UnitPrice,
                item.ProductCode,
                item.ProductLine,
                item.ProductName,
                item.UnitWeightKg,
                item.TierStartsKg,
                item.TierPrices,
                item.FullLoadPrice,
                item.FullLoadFromKg))
            .ToList();
    }
}
