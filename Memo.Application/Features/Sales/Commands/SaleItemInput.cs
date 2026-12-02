namespace Memo.Application.Features.Sales.Commands;

public sealed record SaleItemInput(Guid ProductId, int Quantity);
