using Memo.Domain.Common;
using Memo.Domain.Exceptions;

namespace Memo.Domain.Entities;

public sealed class SaleItem : AuditableEntity
{
    public Guid SaleId { get; private set; }
    public Guid ProductId { get; private set; }
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }

    private SaleItem() { }

    public SaleItem(Guid productId, int quantity, decimal unitPrice)
    {
        Validate(productId, quantity, unitPrice);
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    internal void AssignToSale(Guid saleId)
    {
        if (saleId == Guid.Empty)
            throw new DomainException("A venda é obrigatória.");
        if (SaleId != Guid.Empty && SaleId != saleId)
            throw new DomainException("O item já pertence a outra venda.");

        SaleId = saleId;
    }

    private static void Validate(Guid productId, int quantity, decimal unitPrice)
    {
        if (productId == Guid.Empty)
            throw new DomainException("O produto é obrigatório.");
        if (quantity <= 0)
            throw new DomainException("A quantidade deve ser maior que zero.");
        if (unitPrice <= 0)
            throw new DomainException("O preço unitário deve ser maior que zero.");
    }
}
