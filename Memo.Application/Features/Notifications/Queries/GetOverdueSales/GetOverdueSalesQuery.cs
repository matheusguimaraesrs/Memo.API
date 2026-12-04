using Memo.Application.Common.CQRS;
using Memo.Application.Features.Notifications.Responses;

namespace Memo.Application.Features.Notifications.Queries.GetOverdueSales;

public sealed record GetOverdueSalesQuery : IRequest<IReadOnlyList<OverdueSaleResponse>>;
