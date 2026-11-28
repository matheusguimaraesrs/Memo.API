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
        decimal commission)
    {
        Validate(customerId, companyId, sellerId, saleDate, typeSale, amount, commission);
        CustomerId = customerId;
        CompanyId = companyId;
        SellerId = sellerId;
        SaleDate = saleDate;
        TypeSale = typeSale;
        Amount = amount;
        Commission = commission;
    }
    
    public void Update(
        Guid customerId, 
        Guid companyId, 
        Guid sellerId, 
        DateTime saleDate, 
        TypeSale typeSale, 
        decimal amount, 
        decimal commission)
    {
        Validate(customerId, companyId, sellerId, saleDate, typeSale, amount, commission);
        CustomerId = customerId;
        CompanyId = companyId;
        SellerId = sellerId;
        SaleDate = saleDate;
        TypeSale = typeSale;
        Amount = amount;
        Commission = commission;
    }
    
    private static void Validate(
        Guid customerId, 
        Guid companyId, 
        Guid sellerId, 
        DateTime saleDate, 
        TypeSale typeSale, 
        decimal amount, 
        decimal commission)
    {
        if (customerId == Guid.Empty)
            throw new DomainException("Customer cannot be empty.");
        if (companyId == Guid.Empty)
            throw new DomainException("Company cannot be empty.");
        if (sellerId == Guid.Empty)
            throw new DomainException("Seller cannot be empty.");
        if (saleDate > DateTime.UtcNow)
            throw new DomainException("Date cannot be in the future.");
        if (!Enum.IsDefined(typeSale))
            throw new DomainException("Invalid type sale.");
        if (amount < 0)
            throw new DomainException("Amount cannot be negative.");
        if (amount == 0 && typeSale == TypeSale.SALE)
            throw new DomainException("Sale amount must be greater than zero.");
        if (amount != 0 && typeSale == TypeSale.FREE_SAMPLE)
            throw new DomainException("Free samples must have an amount of zero.");
        if (commission < 0)
            throw new DomainException("Commission cannot be negative.");
        if (commission > 0 && typeSale == TypeSale.FREE_SAMPLE)
            throw new DomainException("Free samples cannot have a commission.");
    }
}