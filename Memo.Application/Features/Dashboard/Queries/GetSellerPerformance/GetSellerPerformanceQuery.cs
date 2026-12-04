using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Responses;

namespace Memo.Application.Features.Dashboard.Queries.GetSellerPerformance;

public sealed record GetSellerPerformanceQuery : IRequest<SellerPerformanceResponse>;
