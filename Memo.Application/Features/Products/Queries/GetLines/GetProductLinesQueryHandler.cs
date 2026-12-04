using Memo.Application.Common.CQRS;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Products.Queries.GetLines;

internal sealed class GetProductLinesQueryHandler(IProductRepository repository)
    : IRequestHandler<GetProductLinesQuery, IReadOnlyList<string>>
{
    public Task<IReadOnlyList<string>> HandleAsync(GetProductLinesQuery request, CancellationToken ct) =>
        repository.GetLinesAsync(request.CompanyId, ct);
}
