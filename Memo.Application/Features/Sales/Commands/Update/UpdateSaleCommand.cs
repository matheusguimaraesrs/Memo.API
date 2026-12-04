using Memo.Application.Common.CQRS;
using Memo.Application.Features.Sales.Commands;
using Memo.Domain.Enums;

namespace Memo.Application.Features.Sales.Commands.Update;

public sealed record UpdateSaleCommand(
    Guid Id,
    Guid CustomerId,
    Guid CompanyId,
    Guid SellerId,
    DateTime SaleDate,
    TypeSale TypeSale,
    IReadOnlyCollection<SaleItemInput> Items,
    bool? IsInstallmentPayment = null,
    int? InstallmentCount = null,
    DateOnly? FirstInstallmentDueDate = null,
    int? InstallmentIntervalDays = null,
    DateOnly? CashDueDate = null,
    string? InvoiceNumber = null,
    DateOnly? BillingDate = null,
    bool IsFullLoad = false) : IRequest<Guid>;
