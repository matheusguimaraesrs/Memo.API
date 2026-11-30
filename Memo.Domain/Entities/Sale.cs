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
            throw new DomainException("Customer cannot be empty.");
        if (companyId == Guid.Empty)
            throw new DomainException("Company cannot be empty.");
        if (sellerId == Guid.Empty)
            throw new DomainException("Seller cannot be empty.");
        if (saleDate > DateTime.UtcNow || saleDate == default)
            throw new DomainException("Date cannot be empty or in the future.");
        if (!Enum.IsDefined(typeSale))
            throw new DomainException("Invalid type sale.");
        if (amount < 0)
            throw new DomainException("Amount cannot be negative.");
        if (amount == 0 && typeSale == TypeSale.SALE)
            throw new DomainException("Sale amount must be greater than zero.");
        if (amount != 0 && typeSale == TypeSale.FREE_SAMPLE)
            throw new DomainException("Free samples must have an amount of zero.");
        if (commissionPercentage <= 0 || commissionPercentage > 100)
            throw new DomainException("Commission percentage must be between 0 and 100.");
    }

    private static decimal CalculateCommission(TypeSale typeSale, decimal amount, decimal commissionPercentage)
    {
        if (typeSale == TypeSale.FREE_SAMPLE)
            return 0m;
        return Math.Round(amount * (commissionPercentage / 100m), 2, MidpointRounding.AwayFromZero);
    }
}