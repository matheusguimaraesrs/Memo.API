using Memo.Domain.Common;
using Memo.Domain.Entities;

namespace Memo.Application.Features.Dashboard;

internal static class PaidCommission
{
    // A receita do vendedor é a comissão, e vale a data do recebimento:
    // o que está faturado e em aberto ainda não é receita.
    public static decimal Between(IEnumerable<Sale> sales, DateOnly from, DateOnly to) =>
        sales.Sum(sale => sale.Installments
            .Where(installment =>
            {
                if (installment.PaidAt is not DateTimeOffset paidAt)
                    return false;
                DateOnly paidOn = BusinessCalendar.ToDate(paidAt);
                return paidOn >= from && paidOn <= to;
            })
            .Sum(sale.CommissionOf));
}
