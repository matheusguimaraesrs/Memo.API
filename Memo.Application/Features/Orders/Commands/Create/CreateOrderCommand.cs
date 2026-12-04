using Memo.Application.Common.CQRS;
using Memo.Application.Features.Sales.Commands;
using Memo.Domain.Enums;

namespace Memo.Application.Features.Orders.Commands.Create;

public sealed record CreateOrderCommand(
    Guid CustomerId,
    Guid CompanyId,
    Guid SellerId,
    DateTime OrderDate,
    TypeSale TypeSale,
    IReadOnlyCollection<SaleItemInput> Items,
    bool IsFullLoad = false,
    int? InstallmentCount = null,
    DateOnly? FirstInstallmentDueDate = null,
    int? InstallmentIntervalDays = null,
    DateOnly? CashDueDate = null) : IRequest<Guid>, IOrderData;
