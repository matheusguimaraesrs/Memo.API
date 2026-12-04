using Memo.Application.Common.CQRS;
using Memo.Application.Features.Invoices.Responses;
using Memo.Application.Features.Sales.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Sales.Queries.GetAll;

internal sealed class GetAllSalesQueryHandler(ISaleRepository repository)
    : IRequestHandler<GetAllSalesQuery, PagedList<SaleResponse>>
{
    public async Task<PagedList<SaleResponse>> HandleAsync(GetAllSalesQuery request, CancellationToken ct)
    {
        PagedList<Sale> pagedList = await repository.GetPagedAsync(
            request.Page, request.PageSize, request.From, request.To, ct);
        IReadOnlyList<SaleResponse> sales = pagedList.Items
            .Select(ToResponse)
            .ToList();

        return new PagedList<SaleResponse>(
            sales,
            pagedList.Page,
            pagedList.PageSize,
            pagedList.TotalItems);
    }

    private static SaleResponse ToResponse(Sale sale) => new(
        sale.Id,
        sale.CustomerId,
        sale.CompanyId,
        sale.SellerId,
        sale.SaleDate,
        sale.TypeSale,
        sale.Amount,
        sale.Commission,
        sale.InstallmentCount,
        sale.FirstInstallmentDueDate,
        sale.InstallmentIntervalDays,
        sale.CashDueDate,
        sale.Invoice is null
            ? null
            : new InvoiceResponse(
                sale.Invoice.Id,
                sale.Invoice.SaleId,
                sale.Invoice.InvoiceNumber,
                sale.Invoice.BillingDate),
        sale.IsOverdue,
        sale.IsPartiallyPaid,
        sale.IsPaid,
        sale.IsFullLoad,
        sale.TotalWeightKg,
        sale.IsCancelled);
}
