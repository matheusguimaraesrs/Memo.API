using Memo.Application.Common.CQRS;
using Memo.Application.Features.Notifications.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Notifications.Queries.GetOverdueSales;

internal sealed class GetOverdueSalesQueryHandler(
    ISaleRepository saleRepository,
    ICustomerRepository customerRepository)
    : IRequestHandler<GetOverdueSalesQuery, IReadOnlyList<OverdueSaleResponse>>
{
    public async Task<IReadOnlyList<OverdueSaleResponse>> HandleAsync(
        GetOverdueSalesQuery request,
        CancellationToken ct)
    {
        DateOnly today = BusinessCalendar.Today;
        IReadOnlyList<Sale> sales = await saleRepository.GetOverdueAsync(today, ct);
        if (sales.Count == 0)
            return [];

        Guid[] customerIds = sales.Select(sale => sale.CustomerId).Distinct().ToArray();
        Dictionary<Guid, string> customerNames =
            (await customerRepository.GetByIdsAsync(customerIds, ct))
            .ToDictionary(customer => customer.Id, customer => customer.Name);

        return sales
            .Select(sale => ToResponse(sale, customerNames.GetValueOrDefault(sale.CustomerId), today))
            .OrderBy(response => response.OldestDueDate)
            .ThenBy(response => response.SaleId)
            .ToArray();
    }

    private static OverdueSaleResponse ToResponse(Sale sale, string? customerName, DateOnly today)
    {
        Installment[] overdue = sale.Installments
            .Where(installment => !installment.IsPaid && installment.DueDate < today)
            .ToArray();
        DateOnly oldestDueDate = overdue.Min(installment => installment.DueDate);

        return new OverdueSaleResponse(
            sale.Id,
            customerName,
            sale.Invoice!.InvoiceNumber,
            overdue.Sum(installment => installment.InstallmentValue),
            overdue.Length,
            oldestDueDate,
            today.DayNumber - oldestDueDate.DayNumber);
    }
}
