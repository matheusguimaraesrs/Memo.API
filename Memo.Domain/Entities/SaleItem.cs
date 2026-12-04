using Memo.Domain.Common;
using Memo.Domain.Exceptions;
using Memo.Domain.ValueObjects;

namespace Memo.Domain.Entities;

/// <summary>
/// Item de venda. Guarda uma cópia dos dados do produto e dos preços no momento da venda,
/// para que alterações no cadastro ou na tabela não modifiquem vendas já registradas.
/// </summary>
public sealed class SaleItem : AuditableEntity
{
    public Guid SaleId { get; private set; }
    public Guid ProductId { get; private set; }
    public int Quantity { get; private set; }
    /// <summary>Preço aplicado conforme o peso total do pedido ou carga fechada.</summary>
    public decimal UnitPrice { get; private set; }
    public string ProductCode { get; private set; } = null!;
    public string ProductLine { get; private set; } = null!;
    public string ProductName { get; private set; } = null!;
    public decimal UnitWeightKg { get; private set; }
    public decimal[] TierStartsKg { get; private set; } = [];
    public decimal[] TierPrices { get; private set; } = [];
    public decimal? FullLoadPrice { get; private set; }
    public decimal? FullLoadFromKg { get; private set; }
    public decimal TotalWeightKg => Quantity * UnitWeightKg;

    private SaleItem() { }

    public SaleItem(Product product, int quantity, PriceSchedule schedule)
    {
        if (product is null)
            throw new DomainException("O produto é obrigatório.");
        if (schedule is null)
            throw new DomainException("O produto não possui preço.");
        if (product.WeightKg <= 0)
            throw new DomainException($"O produto {product.Name} está sem peso cadastrado.");
        ValidateQuantity(quantity);

        ProductId = product.Id;
        Quantity = quantity;
        ProductCode = product.Code;
        ProductLine = product.Line;
        ProductName = product.Name;
        UnitWeightKg = product.WeightKg;
        TierStartsKg = schedule.TierStartsKg.ToArray();
        TierPrices = schedule.TierPrices.ToArray();
        FullLoadPrice = schedule.FullLoadPrice;
        FullLoadFromKg = schedule.FullLoadFromKg;
    }

    /// <summary>Novo item com a quantidade informada, preservando os dados gravados na venda.</summary>
    public SaleItem WithQuantity(int quantity)
    {
        ValidateQuantity(quantity);
        return new SaleItem
        {
            ProductId = ProductId,
            Quantity = quantity,
            ProductCode = ProductCode,
            ProductLine = ProductLine,
            ProductName = ProductName,
            UnitWeightKg = UnitWeightKg,
            TierStartsKg = TierStartsKg.ToArray(),
            TierPrices = TierPrices.ToArray(),
            FullLoadPrice = FullLoadPrice,
            FullLoadFromKg = FullLoadFromKg
        };
    }

    public decimal PriceFor(decimal orderWeightKg, bool isFullLoad) =>
        new PriceSchedule(TierStartsKg, TierPrices, FullLoadPrice, FullLoadFromKg).PriceFor(orderWeightKg, isFullLoad);

    internal void AssignToSale(Guid saleId, decimal unitPrice)
    {
        if (saleId == Guid.Empty)
            throw new DomainException("A venda é obrigatória.");
        if (SaleId != Guid.Empty && SaleId != saleId)
            throw new DomainException("O item já pertence a outra venda.");

        SaleId = saleId;
        UnitPrice = unitPrice;
    }

    private static void ValidateQuantity(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("A quantidade deve ser maior que zero.");
    }
}
