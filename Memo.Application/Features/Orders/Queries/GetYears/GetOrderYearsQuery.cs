using Memo.Application.Common.CQRS;

namespace Memo.Application.Features.Orders.Queries.GetYears;

public sealed record GetOrderYearsQuery : IRequest<IReadOnlyList<int>>;
