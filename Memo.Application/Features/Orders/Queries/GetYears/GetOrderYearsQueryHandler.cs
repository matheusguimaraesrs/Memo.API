using Memo.Application.Common;
using Memo.Application.Common.CQRS;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Orders.Queries.GetYears;

internal sealed class GetOrderYearsQueryHandler(IOrderRepository repository)
    : IRequestHandler<GetOrderYearsQuery, IReadOnlyList<int>>
{
    public async Task<IReadOnlyList<int>> HandleAsync(GetOrderYearsQuery request, CancellationToken ct) =>
        FilterYears.Including(await repository.GetYearsAsync(ct));
}
