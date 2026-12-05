using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Dashboard.Queries.GetSellerPerformance;

/// <summary>Vendas faturadas, lucro e pedidos de cada vendedor, mês a mês, no ano corrente até hoje.</summary>
internal sealed class GetSellerPerformanceQueryHandler(
    ISaleRepository saleRepository,
    IOrderRepository orderRepository,
    ISellerRepository sellerRepository)
    : IRequestHandler<GetSellerPerformanceQuery, SellerPerformanceResponse>
{
    public async Task<SellerPerformanceResponse> HandleAsync(GetSellerPerformanceQuery request, CancellationToken ct)
    {
        DateOnly today = BusinessCalendar.Today;

        IReadOnlyList<Sale> allSales = await saleRepository.GetAllWithBillingAsync(ct);
        IReadOnlyList<Order> allOrders = await orderRepository.GetAllAsync(ct);

        ILookup<Guid, Sale> salesBySeller = allSales
            .Where(sale => !sale.IsCancelled)
            .ToLookup(sale => sale.SellerId);
        ILookup<Guid, Order> ordersBySeller = allOrders.ToLookup(order => order.SellerId);

        var totals = salesBySeller.Select(group => group.Key)
            .Union(ordersBySeller.Select(group => group.Key))
            .Select(id => new SellerPerformanceEntry(
                id,
                null,
                Enumerable.Range(1, 12)
                    .Select(month => ToMonth(month, today, salesBySeller[id], ordersBySeller[id]))
                    .ToArray()))
            // Só aparece quem teve algum movimento no ano.
            .Where(entry => entry.Months.Any(HasActivity))
            .ToArray();

        Dictionary<Guid, string> names = totals.Length == 0
            ? []
            : (await sellerRepository.GetByIdsIncludingDeletedAsync(totals.Select(entry => entry.Id).ToArray(), ct))
                .ToDictionary(seller => seller.Id, seller => seller.Name);

        return new SellerPerformanceResponse(
            today.Year,
            today.Month,
            totals
                .Select(entry => entry with { Name = names.GetValueOrDefault(entry.Id) })
                .OrderByDescending(entry => entry.Months[today.Month - 1].SalesAmount)
                .ThenByDescending(entry => entry.Months.Sum(month => month.SalesAmount))
                .ThenBy(entry => entry.Name)
                .ToArray());
    }

    private static SellerMonthEntry ToMonth(int month, DateOnly today, IEnumerable<Sale> sales, IEnumerable<Order> orders)
    {
        DateOnly start = new(today.Year, month, 1);
        DateOnly end = start.AddMonths(1).AddDays(-1);
        if (end > today)
            end = today;

        bool InMonth(DateOnly date) => date >= start && date <= end;

        Sale[] billed = sales
            .Where(sale => sale.Invoice is not null && InMonth(sale.Invoice.BillingDate))
            .ToArray();
        Order[] placed = orders.Where(order => InMonth(DateOnly.FromDateTime(order.OrderDate))).ToArray();

        return new SellerMonthEntry(
            month,
            billed.Length,
            billed.Sum(sale => sale.Amount),
            PaidCommission.Between(sales, start, end),
            placed.Count(order => order.Status != OrderStatus.CANCELLED),
            placed.Count(order => order.Status == OrderStatus.CANCELLED));
    }

    private static bool HasActivity(SellerMonthEntry month) =>
        month.Sales > 0 || month.Profit > 0 || month.Orders > 0 || month.CancelledOrders > 0;
}
