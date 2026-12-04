using Memo.Application.Common.CQRS;

namespace Memo.Application.Features.Sales.Queries.GetYears;

public sealed record GetSaleYearsQuery : IRequest<IReadOnlyList<int>>;
