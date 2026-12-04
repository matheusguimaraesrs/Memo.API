using Memo.Application.Common.CQRS;
using Memo.Application.Features.Sales.Commands;
using Memo.Domain.Enums;

namespace Memo.Application.Features.Orders.Commands.Update;

public sealed record UpdateOrderCommand(
    Guid Id,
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
