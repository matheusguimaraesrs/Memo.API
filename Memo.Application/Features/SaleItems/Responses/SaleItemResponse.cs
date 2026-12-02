namespace Memo.Application.Features.SaleItems.Responses;

public sealed record SaleItemResponse(
    Guid Id,
    Guid ProductId,
    int Quantity,
    decimal UnitPrice);
