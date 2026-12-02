using Memo.Application.Common.CQRS;
using Memo.Application.Features.Sales.Commands;
using Memo.Domain.Enums;

namespace Memo.Application.Features.Sales.Commands.Create;

public sealed record CreateSaleCommand(
    Guid CustomerId,
    Guid CompanyId,
    Guid SellerId,
    DateTime SaleDate,
    TypeSale TypeSale,
    IReadOnlyCollection<SaleItemInput> Items,
    int? InstallmentCount = null,
    DateOnly? FirstDueDate = null,
    bool? IsInstallmentPayment = null) : IRequest<Guid>;
