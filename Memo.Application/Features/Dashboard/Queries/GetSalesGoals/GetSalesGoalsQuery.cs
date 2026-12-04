using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Responses;

namespace Memo.Application.Features.Dashboard.Queries.GetSalesGoals;

public sealed record GetSalesGoalsQuery : IRequest<SalesGoalsResponse>;
