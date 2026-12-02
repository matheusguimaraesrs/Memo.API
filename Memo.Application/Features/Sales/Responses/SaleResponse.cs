using Memo.Domain.Enums;

namespace Memo.Application.Features.Sales.Responses;

public sealed record SaleResponse(
    Guid Id,
    Guid CustomerId,
    Guid CompanyId,
    Guid SellerId,
    DateTime SaleDate,
    TypeSale TypeSale,
    decimal Amount,
    decimal Commission);
