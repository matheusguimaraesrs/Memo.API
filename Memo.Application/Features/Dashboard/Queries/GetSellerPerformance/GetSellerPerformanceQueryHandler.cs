using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Dashboard.Queries.GetSellerPerformance;

/// <summary>Comissão recebida, vendas faturadas e pedidos de cada vendedor no ano ou no mês.</summary>
internal sealed class GetSellerPerformanceQueryHandler(
    ISaleRepository saleRepository,
    IOrderRepository orderRepository,
    ISellerRepository sellerRepository)
    : IRequestHandler<GetSellerPerformanceQuery, SellerPerformanceResponse>
{
    public async Task<SellerPerformanceResponse> HandleAsync(GetSellerPerformanceQuery request, CancellationToken ct)
    {
        DateOnly today = BusinessCalendar.Today;
        int year = request.Year ?? today.Year;
        DateOnly start = new(year, request.Month ?? 1, 1);
        DateOnly end = (request.Month.HasValue ? start.AddMonths(1) : start.AddYears(1)).AddDays(-1);
        // O período em andamento vai até hoje e é comparado com o mesmo trecho do ano anterior.
        bool running = start <= today && today <= end;
        if (running)
            end = today;
        DateOnly previousStart = start.AddYears(-1);
        DateOnly previousEnd = running
            ? today.AddYears(-1)
            : (request.Month.HasValue ? previousStart.AddMonths(1) : previousStart.AddYears(1)).AddDays(-1);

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
                    PaidCommission.Between(salesBySeller[id], start, end),
                    PaidCommission.Between(salesBySeller[id], previousStart, previousEnd),
                    billed.Length,
                    billed.Sum(sale => sale.Amount),
                    ordersBySeller[id].Count(order => order.Status != OrderStatus.CANCELLED),
                    ordersBySeller[id].Count(order => order.Status == OrderStatus.CANCELLED));
            })
            // Só aparece quem teve algum movimento no período.
            .Where(entry => entry.Commission != 0 || entry.Sales > 0 || entry.Orders > 0 || entry.CancelledOrders > 0)
            .ToArray();

        Dictionary<Guid, string> names = totals.Length == 0
            ? []
            : (await sellerRepository.GetByIdsIncludingDeletedAsync(totals.Select(entry => entry.Id).ToArray(), ct))
                .ToDictionary(seller => seller.Id, seller => seller.Name);

        int firstYear = allSales.Select(sale => sale.SaleDate.Year)
            .Concat(allOrders.Select(order => order.OrderDate.Year))
            .Append(today.Year)
            .Min();

        return new SellerPerformanceResponse(
            year,
            request.Month,
            firstYear,
            totals
                .Select(entry => entry with { Name = names.GetValueOrDefault(entry.Id) })
                .OrderByDescending(entry => entry.Commission)
                .ThenByDescending(entry => entry.SalesAmount)
                .ThenBy(entry => entry.Name)
                .ToArray());
    }

    private static bool IsBetween(DateOnly date, DateOnly from, DateOnly to) => date >= from && date <= to;
}
