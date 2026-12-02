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
    public int InstallmentCount { get; private set; } = 1;
    public int FirstInstallmentDaysAfterBilling { get; private set; }
    public int InstallmentIntervalDays { get; private set; }
    public Invoice? Invoice { get; private set; }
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
        bool amountChanged = updatedAmount != Amount;
        if (_installments.Any(installment => installment.IsPaid) && updatedAmount != Amount)
            throw new DomainException(
                "Não é possível alterar o valor de uma venda que possui parcelas pagas.");
        if (typeSale == TypeSale.FREE_SAMPLE && Invoice is not null)
            throw new DomainException("Não é possível alterar para amostra grátis uma venda já faturada.");
        if (amountChanged && Invoice is not null)
            EnsureScheduleValid(Invoice.BillingDate, InstallmentCount,
                FirstInstallmentDaysAfterBilling, InstallmentIntervalDays, updatedAmount);

        CustomerId = customerId;
        CompanyId = companyId;
        SellerId = sellerId;
        SaleDate = saleDate;
        TypeSale = typeSale;
        ReplaceItems(items);
        Commission = CalculateCommission(typeSale, Amount, commissionPercentage);
        if (amountChanged)
        {
            if (Invoice is not null)
                RebuildInstallments();
            else if (_installments.Count > 0)
                _installments.Clear();
        }
    }

    public void ConfigurePaymentTerms(
        int installmentCount,
        int firstInstallmentDaysAfterBilling,
        int installmentIntervalDays)
    {
        if (installmentCount is < 1 or > 12)
            throw new DomainException("A quantidade de parcelas deve estar entre 1 e 12.");
        if (firstInstallmentDaysAfterBilling < 0)
            throw new DomainException("O prazo do primeiro vencimento não pode ser negativo.");
        if (installmentCount == 1 && installmentIntervalDays != 0)
            throw new DomainException("O intervalo deve ser zero para pagamento à vista.");
        if (installmentCount > 1 && installmentIntervalDays <= 0)
            throw new DomainException("O intervalo entre parcelas deve ser maior que zero.");
        if (TypeSale == TypeSale.FREE_SAMPLE && installmentCount > 1)
            throw new DomainException("Não é possível parcelar uma amostra grátis.");

        bool termsChanged = InstallmentCount != installmentCount ||
            FirstInstallmentDaysAfterBilling != firstInstallmentDaysAfterBilling ||
            InstallmentIntervalDays != installmentIntervalDays;
        if (termsChanged && _installments.Any(installment => installment.IsPaid))
            throw new DomainException("Não é possível alterar a forma de pagamento com parcelas pagas.");
        if (Invoice is not null)
            EnsureScheduleValid(Invoice.BillingDate, installmentCount,
                firstInstallmentDaysAfterBilling, installmentIntervalDays, Amount);

        InstallmentCount = installmentCount;
        FirstInstallmentDaysAfterBilling = firstInstallmentDaysAfterBilling;
        InstallmentIntervalDays = installmentIntervalDays;

        if (termsChanged)
        {
            if (Invoice is not null)
                RebuildInstallments();
            else
                _installments.Clear();
        }
    }

    public Invoice RegisterInvoice(string invoiceNumber, DateOnly billingDate)
    {
        if (TypeSale == TypeSale.FREE_SAMPLE || Amount <= 0)
            throw new DomainException("Não é possível faturar uma amostra grátis ou uma venda sem valor.");
        if (Invoice is not null)
            throw new DomainException("Este pedido já possui uma nota fiscal.");
        if (string.IsNullOrWhiteSpace(invoiceNumber))
            throw new DomainException("O número da nota fiscal é obrigatório.");
        if (billingDate == default || billingDate > DateOnly.FromDateTime(DateTime.UtcNow))
            throw new DomainException("A data de faturamento é obrigatória e não pode ser futura.");
        bool hasHistoricalInstallments = _installments.Count > 0;
        if (!hasHistoricalInstallments)
            EnsureScheduleValid(billingDate, InstallmentCount,
                FirstInstallmentDaysAfterBilling, InstallmentIntervalDays, Amount);

        Invoice = new Invoice(Id, invoiceNumber.Trim(), billingDate);
        if (!hasHistoricalInstallments)
            RebuildInstallments();
        return Invoice;
    }

    public void RemoveInstallmentPlan()
    {
        ConfigurePaymentTerms(1, 0, 0);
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

    private void RebuildInstallments()
    {
        if (Invoice is null)
            return;
        EnsureScheduleValid(Invoice.BillingDate, InstallmentCount,
            FirstInstallmentDaysAfterBilling, InstallmentIntervalDays, Amount);

        _installments.Clear();
        decimal regularValue = decimal.Floor(Amount / InstallmentCount * 100m) / 100m;
        for (int index = 0; index < InstallmentCount; index++)
        {
            decimal value = index == InstallmentCount - 1
                ? Amount - regularValue * (InstallmentCount - 1)
                : regularValue;
            int dueOffset = FirstInstallmentDaysAfterBilling + InstallmentIntervalDays * index;
            var installment = new Installment(
                index + 1,
                Invoice.BillingDate.AddDays(dueOffset),
                value);
            installment.AssignToSale(Id);
            _installments.Add(installment);
        }
    }

    private static void EnsureScheduleValid(
        DateOnly billingDate,
        int installmentCount,
        int firstInstallmentDaysAfterBilling,
        int installmentIntervalDays,
        decimal amount)
    {
        if (amount <= 0)
            throw new DomainException("Não é possível gerar recebíveis para uma venda sem valor.");

        long lastDueOffset = firstInstallmentDaysAfterBilling +
            (long)installmentIntervalDays * (installmentCount - 1);
        if (lastDueOffset > DateOnly.MaxValue.DayNumber - billingDate.DayNumber)
            throw new DomainException("Os prazos de pagamento excedem o limite de data permitido.");

        decimal regularValue = decimal.Floor(amount / installmentCount * 100m) / 100m;
        if (regularValue <= 0)
            throw new DomainException("O valor da venda não permite essa quantidade de parcelas.");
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