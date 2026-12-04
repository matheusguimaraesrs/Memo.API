using Memo.Application.Features.Sales.Commands;
using Memo.Domain.Enums;

namespace Memo.Application.Features.Orders.Commands;

public interface IOrderData
{
    Guid CustomerId { get; }
    Guid CompanyId { get; }
    Guid SellerId { get; }
    DateTime OrderDate { get; }
    TypeSale TypeSale { get; }
    IReadOnlyCollection<SaleItemInput> Items { get; }
    bool IsFullLoad { get; }
    int? InstallmentCount { get; }
    DateOnly? FirstInstallmentDueDate { get; }
    int? InstallmentIntervalDays { get; }
    DateOnly? CashDueDate { get; }
}
