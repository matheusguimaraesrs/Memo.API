using Memo.Application.Common;
using Memo.Application.Common.CQRS;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Sales.Queries.GetYears;

internal sealed class GetSaleYearsQueryHandler(ISaleRepository repository)
    : IRequestHandler<GetSaleYearsQuery, IReadOnlyList<int>>
{
    public async Task<IReadOnlyList<int>> HandleAsync(GetSaleYearsQuery request, CancellationToken ct) =>
        FilterYears.Including(await repository.GetYearsAsync(ct));
}
