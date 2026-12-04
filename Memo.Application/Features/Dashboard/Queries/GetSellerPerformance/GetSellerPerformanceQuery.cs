using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Responses;

namespace Memo.Application.Features.Dashboard.Queries.GetSellerPerformance;

/// <summary>Sem ano, vale o corrente; sem mês, o ano inteiro.</summary>
public sealed record GetSellerPerformanceQuery(int? Year = null, int? Month = null)
    : IRequest<SellerPerformanceResponse>;
