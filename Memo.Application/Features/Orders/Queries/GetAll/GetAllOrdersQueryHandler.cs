using Memo.Application.Common.CQRS;
using Memo.Application.Features.Orders.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Orders.Queries.GetAll;

internal sealed class GetAllOrdersQueryHandler(
    IOrderRepository repository,
    IProductRepository productRepository,
    IPriceTableRepository priceTableRepository) : IRequestHandler<GetAllOrdersQuery, PagedList<OrderResponse>>
{
    public async Task<PagedList<OrderResponse>> HandleAsync(GetAllOrdersQuery request, CancellationToken ct)
    {
        PagedList<Order> orders = await repository.GetPagedAsync(
            request.Page, request.PageSize, request.Status, request.From, request.To, ct);
        var responses = await OrderResponseFactory.CreateAsync(
            orders.Items.ToList(), productRepository, priceTableRepository, ct);
        return new PagedList<OrderResponse>(responses, orders.Page, orders.PageSize, orders.TotalItems);
    }
}
