using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Dashboard.Queries.GetSalesPerformance;

/// <summary>Receita recebida e pedidos do ano, comparados ao mesmo período do ano anterior.</summary>
internal sealed class GetSalesPerformanceQueryHandler(
    ISaleRepository saleRepository,
    IOrderRepository orderRepository)
    : IRequestHandler<GetSalesPerformanceQuery, SalesPerformanceResponse>
{
    public async Task<SalesPerformanceResponse> HandleAsync(GetSalesPerformanceQuery request, CancellationToken ct)
    {
        DateOnly today = BusinessCalendar.Today;
        DateOnly start = new(today.Year, 1, 1);
        DateOnly previousStart = start.AddYears(-1);
        DateOnly previousEnd = today.AddYears(-1);

        IReadOnlyList<Sale> sales = await saleRepository.GetInvoicedWithInstallmentsAsync(ct);
        Installment[] paid = sales
            .SelectMany(sale => sale.Installments)
            .Where(installment => installment.IsPaid)
            .ToArray();
        int orders = await orderRepository.CountPlacedBetweenAsync(start, today, ct);
        int previousOrders = await orderRepository.CountPlacedBetweenAsync(previousStart, previousEnd, ct);

        int cancelled = await orderRepository.CountCancelledBetweenAsync(start, today, ct);
        int previousCancelled = await orderRepository.CountCancelledBetweenAsync(previousStart, previousEnd, ct);

        return new SalesPerformanceResponse(
            today.Year,
            SumPaidBetween(paid, start, today),
            SumPaidBetween(paid, previousStart, previousEnd),
            orders,
            previousOrders,
            MonthlyAverage(orders, today),
            cancelled,
            previousCancelled,
            MonthlyAverage(cancelled, today));
    }

    // O mês corrente conta como um mês da média.
    private static decimal MonthlyAverage(int count, DateOnly today) => Math.Round((decimal)count / today.Month, 1);

    // Vale a data do recebimento; o que está faturado e em aberto ainda não é receita.
    private static decimal SumPaidBetween(IEnumerable<Installment> paid, DateOnly from, DateOnly to) =>
        paid
            .Where(installment =>
            {
                DateOnly paidOn = BusinessCalendar.ToDate(installment.PaidAt!.Value);
                return paidOn >= from && paidOn <= to;
            })
            .Sum(installment => installment.InstallmentValue);
}
