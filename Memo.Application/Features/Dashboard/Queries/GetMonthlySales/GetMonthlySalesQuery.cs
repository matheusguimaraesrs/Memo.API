using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Responses;

namespace Memo.Application.Features.Dashboard.Queries.GetMonthlySales;

public sealed record GetMonthlySalesQuery : IRequest<MonthlySalesResponse>;
