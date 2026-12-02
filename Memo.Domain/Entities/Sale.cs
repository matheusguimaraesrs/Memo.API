using Memo.Domain.Common;
using Memo.Domain.Enums;
using Memo.Domain.Exceptions;

namespace Memo.Domain.Entities;

public sealed class Sale : AuditableEntity
{
    public Guid CustomerId { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid SellerId { get; private set; }
    public DateTime SaleDate { get; private set; }
    public TypeSale TypeSale { get; private set; }
    public decimal Amount { get; private set; }
    public decimal Commission { get; private set; }

    private Sale() { }

    public Sale(
        Guid customerId, 
        Guid companyId, 
        Guid sellerId, 
        DateTime saleDate, 
        TypeSale typeSale, 
        decimal amount, 
        decimal commissionPercentage)
    {
        Validate(customerId, companyId, sellerId, saleDate, typeSale, amount, commissionPercentage);
        CustomerId = customerId;
        CompanyId = companyId;
        SellerId = sellerId;
        SaleDate = saleDate;
        TypeSale = typeSale;
        Amount = amount;
        Commission = CalculateCommission(typeSale, amount, commissionPercentage);
    }
    
    public void Update(
        Guid customerId, 
        Guid companyId, 
        Guid sellerId, 
        DateTime saleDate, 
        TypeSale typeSale, 
        decimal amount, 
        decimal commissionPercentage)
    {
        Validate(customerId, companyId, sellerId, saleDate, typeSale, amount, commissionPercentage);
        CustomerId = customerId;
        CompanyId = companyId;
        SellerId = sellerId;
        SaleDate = saleDate;
        TypeSale = typeSale;
        Amount = amount;
        Commission = CalculateCommission(typeSale, amount, commissionPercentage);
    }
    
    private static void Validate(
        Guid customerId, 
        Guid companyId, 
        Guid sellerId, 
        DateTime saleDate, 
        TypeSale typeSale, 
        decimal amount, 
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
        if (amount < 0)
            throw new DomainException("A quantidade não pode ser negativa.");
        if (amount == 0 && typeSale == TypeSale.SALE)
            throw new DomainException("A quantidade da venda deve ser maior que zero.");
        if (amount != 0 && typeSale == TypeSale.FREE_SAMPLE)
            throw new DomainException("Amostras grátis devem ter quantidade igual a zero.");
        if (commissionPercentage <= 0 || commissionPercentage > 100)
            throw new DomainException("A porcentagem de comissão deve estar entre 0 e 100.");
    }

    private static decimal CalculateCommission(TypeSale typeSale, decimal amount, decimal commissionPercentage)
    {
        if (typeSale == TypeSale.FREE_SAMPLE)
            return 0m;
        return Math.Round(amount * (commissionPercentage / 100m), 2, MidpointRounding.AwayFromZero);
    }
}