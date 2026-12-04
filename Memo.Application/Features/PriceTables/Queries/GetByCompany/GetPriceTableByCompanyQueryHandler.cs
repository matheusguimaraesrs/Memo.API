using Memo.Application.Common.CQRS;
using Memo.Application.Features.PriceTables.Responses;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.PriceTables.Queries.GetByCompany;

internal sealed class GetPriceTableByCompanyQueryHandler(
    IPriceTableRepository repository,
    IProductRepository productRepository)
    : IRequestHandler<GetPriceTableByCompanyQuery, PriceTableResponse>
{
    public async Task<PriceTableResponse> HandleAsync(GetPriceTableByCompanyQuery request, CancellationToken ct)
    {
        PriceTable? table = await repository.GetByCompanyIdAsync(request.CompanyId, ct);
        if (table is null)
            throw new EntityNotFoundException<PriceTable>();

        // Preços de produtos excluídos ou movidos para outra empresa não são devolvidos.
        HashSet<Guid> productIds = (await productRepository.GetByCompanyIdAsync(request.CompanyId, ct))
            .Select(product => product.Id)
            .ToHashSet();

        return new PriceTableResponse(
            table.Id,
            table.CompanyId,
            table.Name,
            table.ReferenceMonth,
            table.TierStartsKg,
            table.Items
                .Where(item => productIds.Contains(item.ProductId))
                .Select(item => new PriceTableItemResponse(item.ProductId, item.TierPrices, item.FullLoadPrice))
                .ToList(),
            table.FullLoadFromKg,
            table.HasFullLoad);
    }
}
