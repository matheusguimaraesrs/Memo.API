using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Dashboard.Queries.GetSellerPerformance;

/// <summary>Vendas faturadas e pedidos de cada vendedor no mês vigente, até hoje.</summary>
internal sealed class GetSellerPerformanceQueryHandler(
    ISaleRepository saleRepository,
    IOrderRepository orderRepository,
    ISellerRepository sellerRepository)
    : IRequestHandler<GetSellerPerformanceQuery, SellerPerformanceResponse>
{
    public async Task<SellerPerformanceResponse> HandleAsync(GetSellerPerformanceQuery request, CancellationToken ct)
    {
        DateOnly end = BusinessCalendar.Today;
        DateOnly start = new(end.Year, end.Month, 1);

        IReadOnlyList<Sale> allSales = await saleRepository.GetAllWithBillingAsync(ct);
        IReadOnlyList<Order> allOrders = await orderRepository.GetAllAsync(ct);

        Sale[] sales = allSales.Where(sale => !sale.IsCancelled && sale.Invoice is not null).ToArray();
        ILookup<Guid, Sale> salesBySeller = sales.ToLookup(sale => sale.SellerId);
        ILookup<Guid, Order> ordersBySeller = allOrders
            .Where(order => IsBetween(DateOnly.FromDateTime(order.OrderDate), start, end))
            .ToLookup(order => order.SellerId);

        var totals = salesBySeller.Select(group => group.Key)
            .Union(ordersBySeller.Select(group => group.Key))
            .Select(id =>
            {
                Sale[] billed = salesBySeller[id]
                    .Where(sale => IsBetween(sale.Invoice!.BillingDate, start, end))
                    .ToArray();
                return new SellerPerformanceEntry(
                    id,
                    null,
                    billed.Length,
                    billed.Sum(sale => sale.Amount),
                    ordersBySeller[id].Count(order => order.Status != OrderStatus.CANCELLED),
                    ordersBySeller[id].Count(order => order.Status == OrderStatus.CANCELLED));
            })
            // Só aparece quem teve algum movimento no período.
            .Where(entry => entry.Sales > 0 || entry.Orders > 0 || entry.CancelledOrders > 0)
            .ToArray();

        Dictionary<Guid, string> names = totals.Length == 0
            ? []
            : (await sellerRepository.GetByIdsIncludingDeletedAsync(totals.Select(entry => entry.Id).ToArray(), ct))
                .ToDictionary(seller => seller.Id, seller => seller.Name);

        return new SellerPerformanceResponse(
            end.Year,
            end.Month,
            totals
                .Select(entry => entry with { Name = names.GetValueOrDefault(entry.Id) })
                .OrderByDescending(entry => entry.SalesAmount)
                .ThenByDescending(entry => entry.Orders)
                .ThenBy(entry => entry.Name)
                .ToArray());
    }

    private static bool IsBetween(DateOnly date, DateOnly from, DateOnly to) => date >= from && date <= to;
}
