using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Responses;

namespace Memo.Application.Features.Dashboard.Queries.GetSalesCashFlow;

public sealed record GetSalesCashFlowQuery : IRequest<IReadOnlyList<SaleCashFlowEntryResponse>>;
