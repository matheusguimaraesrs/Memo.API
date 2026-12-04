using Memo.Domain.Entities;
using Memo.Domain.ValueObjects;

namespace Memo.Application.Tests;

internal static class TestSaleItem
{
    public static Product Product(Guid? companyId = null) =>
        new("1", "FARINHA 25kg", "Test product", null, 25m, companyId ?? Guid.NewGuid());

    /// <summary>Item com o mesmo preço em qualquer faixa de peso.</summary>
    public static SaleItem Create(decimal unitPrice, int quantity = 1, Product? product = null) =>
        new(product ?? Product(), quantity, new PriceSchedule([0m], [unitPrice], unitPrice));
}
