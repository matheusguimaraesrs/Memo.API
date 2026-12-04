using Memo.Application.Common.CQRS;
using Memo.Application.Features.Orders.Responses;
using Memo.Domain.Common;
using Memo.Domain.Enums;

namespace Memo.Application.Features.Orders.Queries.GetAll;

/// <summary>As datas filtram a data do pedido, incluindo os extremos.</summary>
public sealed record GetAllOrdersQuery(
    int Page,
    int PageSize,
    OrderStatus? Status = null,
    DateOnly? From = null,
    DateOnly? To = null)
    : IRequest<PagedList<OrderResponse>>;
