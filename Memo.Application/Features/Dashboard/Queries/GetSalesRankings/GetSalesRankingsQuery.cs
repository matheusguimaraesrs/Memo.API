using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Responses;

namespace Memo.Application.Features.Dashboard.Queries.GetSalesRankings;

public sealed record GetSalesRankingsQuery : IRequest<SalesRankingsResponse>;
