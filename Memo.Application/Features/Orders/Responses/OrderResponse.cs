using Memo.Domain.Enums;

namespace Memo.Application.Features.Orders.Responses;

public sealed record OrderResponse(
    Guid Id,
    Guid CustomerId,
    Guid CompanyId,
    Guid SellerId,
    DateTime OrderDate,
    TypeSale TypeSale,
    bool IsFullLoad,
    OrderStatus Status,
    Guid? SaleId,
    decimal Amount,
    decimal TotalWeightKg,
    int InstallmentCount,
    DateOnly? FirstInstallmentDueDate,
    int InstallmentIntervalDays,
    DateOnly? CashDueDate,
    IReadOnlyList<OrderItemResponse> Items,
    string? PriceWarning);

public sealed record OrderItemResponse(
    Guid ProductId,
    int Quantity,
    string ProductCode,
    string ProductName,
    decimal UnitWeightKg,
    decimal UnitPrice);
