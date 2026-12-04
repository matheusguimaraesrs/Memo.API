using Memo.Domain.Common;

namespace Memo.Domain.Entities;

public sealed class OrderItem : AuditableEntity
{
    public Guid OrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public int Quantity { get; private set; }
    public string ProductCode { get; private set; } = null!;
    public string ProductName { get; private set; } = null!;
    public decimal UnitWeightKg { get; private set; }
    /// <summary>Preço estimado quando o pedido foi salvo; o valor definitivo é o do faturamento.</summary>
    public decimal UnitPrice { get; private set; }

    private OrderItem() { }

    internal OrderItem(Guid orderId, SaleItem line, decimal unitPrice)
    {
        OrderId = orderId;
        ProductId = line.ProductId;
        Quantity = line.Quantity;
        ProductCode = line.ProductCode;
        ProductName = line.ProductName;
        UnitWeightKg = line.UnitWeightKg;
        UnitPrice = unitPrice;
    }
}
