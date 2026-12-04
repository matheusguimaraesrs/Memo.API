using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Responses;

namespace Memo.Application.Features.Dashboard.Queries.GetSalesPerformance;

public sealed record GetSalesPerformanceQuery : IRequest<SalesPerformanceResponse>;
