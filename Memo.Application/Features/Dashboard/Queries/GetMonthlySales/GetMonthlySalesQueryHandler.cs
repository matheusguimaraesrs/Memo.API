using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Dashboard.Queries.GetMonthlySales;

internal sealed class GetMonthlySalesQueryHandler(
    ISaleRepository saleRepository,
    IOrderRepository orderRepository)
    : IRequestHandler<GetMonthlySalesQuery, MonthlySalesResponse>
{
    public async Task<MonthlySalesResponse> HandleAsync(GetMonthlySalesQuery request, CancellationToken ct)
    {
        int year = BusinessCalendar.Today.Year;
        IReadOnlyList<Sale> sales = await saleRepository.GetAllWithBillingAsync(ct);
        IReadOnlyList<Order> orders = await orderRepository.GetAllAsync(ct);

        var placed = orders
            .Where(order => order.Status != OrderStatus.CANCELLED)
            .Select(order => (Date: DateOnly.FromDateTime(order.OrderDate), order.Amount))
            .ToArray();
        var billed = sales
            .Where(sale => !sale.IsCancelled && sale.Invoice is not null)
            .Select(sale => (Date: sale.Invoice!.BillingDate, sale.Amount))
            .ToArray();
        // Valor: o que foi recebido no mês, como na receita total.
        var received = sales
            .Where(sale => !sale.IsCancelled)
            .SelectMany(sale => sale.Installments)
            .Where(installment => installment.IsPaid)
            .Select(installment => (
                Date: BusinessCalendar.ToDate(installment.PaidAt!.Value),
                Amount: installment.InstallmentValue))
            .ToArray();
        // Quantidade: vendas quitadas, no mês do último pagamento.
        DateOnly[] settled = sales
            .Where(sale => !sale.IsCancelled && sale.IsPaid)
            .Select(sale => BusinessCalendar.ToDate(sale.Installments.Max(installment => installment.PaidAt!.Value)))
            .ToArray();

        // A venda cancelada que veio de um pedido já aparece como o pedido cancelado.
        Order[] cancelledOrders = orders.Where(order => order.Status == OrderStatus.CANCELLED).ToArray();
        HashSet<Guid> salesOfCancelledOrders = cancelledOrders
            .Where(order => order.SaleId.HasValue)
            .Select(order => order.SaleId!.Value)
            .ToHashSet();
        var cancelled = cancelledOrders
            .Select(order => (Date: DateOnly.FromDateTime(order.OrderDate), order.Amount))
            .Concat(sales
                .Where(sale => sale.IsCancelled && !salesOfCancelledOrders.Contains(sale.Id))
                .Select(sale => (Date: DateOnly.FromDateTime(sale.SaleDate), sale.Amount)))
            .ToArray();

        MonthlySalesEntry[] months = Enumerable.Range(1, 12)
            .Select(month =>
            {
                bool InMonth(DateOnly date) => date.Year == year && date.Month == month;
                SalesTotal Total(IEnumerable<(DateOnly Date, decimal Amount)> entries)
                {
                    decimal[] amounts = entries.Where(entry => InMonth(entry.Date)).Select(entry => entry.Amount).ToArray();
                    return new SalesTotal(amounts.Length, amounts.Sum());
                }

                return new MonthlySalesEntry(
                    month,
                    Total(placed),
                    Total(billed),
                    new SalesTotal(settled.Count(InMonth), Total(received).Amount),
                    Total(cancelled));
            })
            .ToArray();

        return new MonthlySalesResponse(year, months);
    }
}
