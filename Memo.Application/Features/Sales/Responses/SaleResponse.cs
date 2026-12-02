using Memo.Domain.Enums;
using Memo.Application.Features.Invoices.Responses;

namespace Memo.Application.Features.Sales.Responses;

public sealed record SaleResponse(
    Guid Id,
    Guid CustomerId,
    Guid CompanyId,
    Guid SellerId,
    DateTime SaleDate,
    TypeSale TypeSale,
    decimal Amount,
    decimal Commission,
    int InstallmentCount,
    int FirstInstallmentDaysAfterBilling,
    int InstallmentIntervalDays,
    DateOnly? CashDueDate,
    InvoiceResponse? Invoice);
