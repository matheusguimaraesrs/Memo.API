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
    DateOnly? FirstInstallmentDueDate,
    int InstallmentIntervalDays,
    DateOnly? CashDueDate,
    InvoiceResponse? Invoice,
    bool IsOverdue,
    bool IsPartiallyPaid,
    bool IsPaid,
    bool IsFullLoad,
    decimal TotalWeightKg,
    bool IsCancelled);
