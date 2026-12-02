using Memo.Domain.Common;
using Memo.Domain.Enums;
using Memo.Domain.Exceptions;

namespace Memo.Domain.Entities;

public sealed class Sale : AuditableEntity
{
    private readonly List<SaleItem> _items = [];
    private readonly List<Installment> _installments = [];

    public Guid CustomerId { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid SellerId { get; private set; }
    public DateTime SaleDate { get; private set; }
    public TypeSale TypeSale { get; private set; }
    public decimal Amount { get; private set; }
    public decimal Commission { get; private set; }
    public IReadOnlyCollection<SaleItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<Installment> Installments => _installments.AsReadOnly();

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
        decimal updatedAmount = CalculateAmount(typeSale, items);
        if (_installments.Count > 0 && updatedAmount != Amount)
            throw new DomainException(
                "Remova o plano de parcelas não pagas antes de alterar o valor da venda.");

        CustomerId = customerId;
        CompanyId = companyId;
        SellerId = sellerId;
        SaleDate = saleDate;
        TypeSale = typeSale;
        ReplaceItems(items);
        Commission = CalculateCommission(typeSale, Amount, commissionPercentage);
    }

    public IReadOnlyCollection<Installment> CreateInstallmentPlan(
        int installmentCount,
        DateOnly firstDueDate)
    {
        if (TypeSale == TypeSale.FREE_SAMPLE || Amount <= 0)
            throw new DomainException("Não é possível parcelar uma amostra grátis ou uma venda sem valor.");
        if (_installments.Count > 0)
            throw new DomainException("A venda já possui um plano de parcelas.");
        if (installmentCount is < 1 or > 120)
            throw new DomainException("A quantidade de parcelas deve estar entre 1 e 120.");
        if (firstDueDate == default)
            throw new DomainException("A data do primeiro vencimento é obrigatória.");

        decimal regularValue = decimal.Floor(Amount / installmentCount * 100m) / 100m;
        if (regularValue <= 0)
            throw new DomainException("O valor da venda não permite essa quantidade de parcelas.");

        for (int index = 0; index < installmentCount; index++)
        {
            decimal value = index == installmentCount - 1
                ? Amount - regularValue * (installmentCount - 1)
                : regularValue;
            var installment = new Installment(
                index + 1,
                firstDueDate.AddMonths(index),
                value);
            installment.AssignToSale(Id);
            _installments.Add(installment);
        }

        return _installments.AsReadOnly();
    }

    public void RemoveInstallmentPlan()
    {
        if (_installments.Any(installment => installment.IsPaid))
            throw new DomainException("Não é possível remover um plano que possui parcelas pagas.");

        _installments.Clear();
    }

    public void EnsureCanBeDeleted()
    {
        if (_installments.Any(installment => installment.IsPaid))
            throw new DomainException("Não é possível excluir uma venda que possui parcelas pagas.");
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