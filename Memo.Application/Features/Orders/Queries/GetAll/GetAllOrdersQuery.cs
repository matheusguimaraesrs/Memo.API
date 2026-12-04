using Memo.Application.Common.CQRS;
using Memo.Application.Features.Orders.Responses;
using Memo.Domain.Common;
using Memo.Domain.Enums;

namespace Memo.Application.Features.Orders.Queries.GetAll;

public sealed record GetAllOrdersQuery(int Page, int PageSize, OrderStatus? Status = null)
    : IRequest<PagedList<OrderResponse>>;
