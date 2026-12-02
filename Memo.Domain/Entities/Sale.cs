using Memo.Domain.Common;
using Memo.Domain.Enums;
using Memo.Domain.Exceptions;

namespace Memo.Domain.Entities;

public sealed class Sale : AuditableEntity
{
    private readonly List<SaleItem> _items = [];

    public Guid CustomerId { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid SellerId { get; private set; }
    public DateTime SaleDate { get; private set; }
    public TypeSale TypeSale { get; private set; }
    public decimal Amount { get; private set; }
    public decimal Commission { get; private set; }
    public IReadOnlyCollection<SaleItem> Items => _items.AsReadOnly();

    private Sale() { }

    public Sale(
        Guid customerId,
        Guid companyId,
        Guid sellerId,
        DateTime saleDate,
        TypeSale typeSale,
        IReadOnlyCollection<SaleItem> items,
        decimal commissionPercentage)
    {
        Validate(customerId, companyId, sellerId, saleDate, typeSale, items, commissionPercentage);
        CustomerId = customerId;
        CompanyId = companyId;
        SellerId = sellerId;
        SaleDate = saleDate;
        TypeSale = typeSale;
        ReplaceItems(items);
        Commission = CalculateCommission(typeSale, Amount, commissionPercentage);
    }

    public void Update(
        Guid customerId,
        Guid companyId,
        Guid sellerId,
        DateTime saleDate,
        TypeSale typeSale,
        IReadOnlyCollection<SaleItem> items,
        decimal commissionPercentage)
    {
        Validate(customerId, companyId, sellerId, saleDate, typeSale, items, commissionPercentage);
        CustomerId = customerId;
        CompanyId = companyId;
        SellerId = sellerId;
        SaleDate = saleDate;
        TypeSale = typeSale;
        ReplaceItems(items);
        Commission = CalculateCommission(typeSale, Amount, commissionPercentage);
    }

    private static void Validate(
        Guid customerId,
        Guid companyId,
        Guid sellerId,
        DateTime saleDate,
        TypeSale typeSale,
        IReadOnlyCollection<SaleItem> items,
        decimal commissionPercentage)
    {
        if (customerId == Guid.Empty)
            throw new DomainException("O cliente é obrigatório.");
        if (companyId == Guid.Empty)
            throw new DomainException("A empresa é obrigatória.");
        if (sellerId == Guid.Empty)
            throw new DomainException("O vendedor é obrigatório.");
        if (saleDate > DateTime.UtcNow || saleDate == default)
            throw new DomainException("A data é obrigatória e não pode ser futura.");
        if (!Enum.IsDefined(typeSale))
            throw new DomainException("O tipo de venda é inválido.");
        if (items is null || items.Count == 0)
            throw new DomainException("A venda deve possuir pelo menos um item.");
        if (items.Any(item => item is null))
            throw new DomainException("Os itens da venda são inválidos.");
        if (commissionPercentage <= 0 || commissionPercentage > 100)
            throw new DomainException("A porcentagem de comissão deve estar entre 0 e 100.");
    }

    private void ReplaceItems(IReadOnlyCollection<SaleItem> items)
    {
        decimal amount = CalculateAmount(TypeSale, items);
        if (amount > 9_999_999_999.99m)
            throw new DomainException("O valor total da venda excede o limite permitido.");

        foreach (SaleItem item in items)
            item.AssignToSale(Id);

        _items.Clear();
        _items.AddRange(items);
        Amount = amount;
    }

    private static decimal CalculateAmount(TypeSale typeSale, IEnumerable<SaleItem> items)
    {
        if (typeSale == TypeSale.FREE_SAMPLE)
            return 0m;
        return items.Sum(item => item.Quantity * item.UnitPrice);
    }

    private static decimal CalculateCommission(TypeSale typeSale, decimal amount, decimal commissionPercentage)
    {
        if (typeSale == TypeSale.FREE_SAMPLE)
            return 0m;
        return Math.Round(amount * (commissionPercentage / 100m), 2, MidpointRounding.AwayFromZero);
    }
}