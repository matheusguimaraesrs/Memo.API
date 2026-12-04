using System.Globalization;
using Memo.Domain.Common;
using Memo.Domain.Enums;
using Memo.Domain.Exceptions;

namespace Memo.Domain.Entities;

public sealed class Sale : AuditableEntity
{
    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

    private readonly List<SaleItem> _items = [];
    private readonly List<Installment> _installments = [];

    public Guid CustomerId { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid SellerId { get; private set; }
    public DateTime SaleDate { get; private set; }
    public TypeSale TypeSale { get; private set; }
    public decimal Amount { get; private set; }
    public decimal Commission { get; private set; }
    public bool IsFullLoad { get; private set; }
    public decimal TotalWeightKg { get; private set; }
    public int InstallmentCount { get; private set; } = 1;
    public DateOnly? FirstInstallmentDueDate { get; private set; }
    public int InstallmentIntervalDays { get; private set; }
    public DateOnly? CashDueDate { get; private set; }
    public Invoice? Invoice { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public bool IsCancelled => CancelledAt.HasValue;
    public IReadOnlyCollection<SaleItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<Installment> Installments => _installments.AsReadOnly();
    public bool IsPartiallyPaid =>
        _installments.Any(installment => installment.IsPaid) &&
        _installments.Any(installment => !installment.IsPaid);
    public bool IsOverdue => _installments.Any(installment =>
        !installment.IsPaid && installment.DueDate < BusinessCalendar.Today);
    public bool IsPaid => _installments.Count > 0 && _installments.All(installment => installment.IsPaid);

    private Sale() { }

    public Sale(
        Guid customerId,
        Guid companyId,
        Guid sellerId,
        DateTime saleDate,
        TypeSale typeSale,
        IReadOnlyCollection<SaleItem> items,
        decimal commissionPercentage,
        bool isFullLoad = false)
    {
        Validate(customerId, companyId, sellerId, saleDate, typeSale, items, commissionPercentage);
        CustomerId = customerId;
        CompanyId = companyId;
        SellerId = sellerId;
        SaleDate = saleDate;
        TypeSale = typeSale;
        IsFullLoad = isFullLoad;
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
        decimal commissionPercentage,
        bool isFullLoad = false)
    {
        EnsureNotCancelled();
        Validate(customerId, companyId, sellerId, saleDate, typeSale, items, commissionPercentage);
        decimal updatedAmount = CalculateAmount(typeSale, items, isFullLoad);
        bool amountChanged = updatedAmount != Amount;
        if (_installments.Any(installment => installment.IsPaid) && updatedAmount != Amount)
            throw new DomainException(
                "Não é possível alterar o valor de uma venda que possui parcelas pagas.");
        if (typeSale == TypeSale.FREE_SAMPLE && Invoice is not null)
            throw new DomainException("Não é possível alterar para amostra grátis uma venda já faturada.");
        if (amountChanged && Invoice is not null)
            EnsureScheduleValid(
                InstallmentCount,
                FirstInstallmentDueDate,
                InstallmentIntervalDays,
                CashDueDate,
                updatedAmount);

        CustomerId = customerId;
        CompanyId = companyId;
        SellerId = sellerId;
        SaleDate = saleDate;
        TypeSale = typeSale;
        IsFullLoad = isFullLoad;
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

    /// <summary>
    /// Parte da comissão que cabe a uma parcela, proporcional ao valor dela.
    /// O arredondamento é acumulado, então as parcelas somam exatamente a comissão da venda.
    /// </summary>
    public decimal CommissionOf(Installment installment)
    {
        if (!_installments.Contains(installment))
            throw new DomainException("A parcela não pertence a esta venda.");

        decimal before = _installments
            .Where(other => other.InstallmentNumber < installment.InstallmentNumber)
            .Sum(other => other.InstallmentValue);
        return CommissionUpTo(before + installment.InstallmentValue) - CommissionUpTo(before);
    }

    private decimal CommissionUpTo(decimal value) =>
        Math.Round(Commission * value / Amount, 2, MidpointRounding.AwayFromZero);

    public void ConfigurePaymentTerms(
        int installmentCount,
        DateOnly? firstInstallmentDueDate,
        int installmentIntervalDays,
        DateOnly? cashDueDate = null,
        DateOnly? minimumPaymentDate = null)
    {
        EnsureNotCancelled();
        if (installmentCount is < 1 or > 12)
            throw new DomainException("A quantidade de parcelas deve estar entre 1 e 12.");
        if (installmentCount == 1 && installmentIntervalDays != 0)
            throw new DomainException("O intervalo deve ser zero para pagamento à vista.");
        if (installmentCount > 1 && installmentIntervalDays <= 0)
            throw new DomainException("O intervalo entre parcelas deve ser maior que zero.");
        if (installmentCount == 1 && firstInstallmentDueDate.HasValue)
            throw new DomainException("A data da primeira parcela só deve ser informada para parcelamento.");
        if (installmentCount > 1 && !firstInstallmentDueDate.HasValue)
            throw new DomainException("A data da primeira parcela é obrigatória.");
        if (firstInstallmentDueDate.HasValue && firstInstallmentDueDate.Value == default)
            throw new DomainException("A data da primeira parcela é inválida.");
        DateOnly paymentStartDate = minimumPaymentDate ??
            Invoice?.BillingDate ??
            DateOnly.FromDateTime(SaleDate);
        if (firstInstallmentDueDate is DateOnly firstDueDate && firstDueDate < paymentStartDate)
            throw new DomainException("A data da primeira parcela não pode ser anterior à data de faturamento.");
        if (installmentCount > 1 && cashDueDate.HasValue)
            throw new DomainException("A data do pagamento à vista não pode ser informada para um parcelamento.");
        if (cashDueDate.HasValue && cashDueDate.Value == default)
            throw new DomainException("A data do pagamento à vista é inválida.");
        if (TypeSale == TypeSale.SALE && installmentCount == 1 && !cashDueDate.HasValue)
            throw new DomainException("A data do pagamento à vista é obrigatória.");
        if (TypeSale == TypeSale.FREE_SAMPLE && installmentCount > 1)
            throw new DomainException("Não é possível parcelar uma amostra grátis.");

        bool termsChanged = InstallmentCount != installmentCount ||
            FirstInstallmentDueDate != firstInstallmentDueDate ||
            InstallmentIntervalDays != installmentIntervalDays ||
            CashDueDate != cashDueDate;
        if (TypeSale == TypeSale.SALE &&
            installmentCount == 1 &&
            cashDueDate is DateOnly cashDate &&
            cashDate < paymentStartDate)
            throw new DomainException("A data do pagamento não pode ser anterior à data de faturamento.");
        if (termsChanged && _installments.Any(installment => installment.IsPaid))
            throw new DomainException("Não é possível alterar a forma de pagamento com parcelas pagas.");
        if (Invoice is not null)
            EnsureScheduleValid(installmentCount, firstInstallmentDueDate, installmentIntervalDays, cashDueDate, Amount);

        InstallmentCount = installmentCount;
        FirstInstallmentDueDate = installmentCount > 1 ? firstInstallmentDueDate : null;
        InstallmentIntervalDays = installmentIntervalDays;
        CashDueDate = installmentCount == 1 ? cashDueDate : null;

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
        EnsureNotCancelled();
        if (TypeSale == TypeSale.FREE_SAMPLE || Amount <= 0)
            throw new DomainException("Não é possível faturar uma amostra grátis ou uma venda sem valor.");
        if (Invoice is not null)
            throw new DomainException("Este pedido já possui uma nota fiscal.");
        if (string.IsNullOrWhiteSpace(invoiceNumber))
            throw new DomainException("O número da nota fiscal é obrigatório.");
        if (billingDate == default || billingDate > DateOnly.FromDateTime(DateTime.UtcNow))
            throw new DomainException("A data de faturamento é obrigatória e não pode ser futura.");
        
        bool hasHistoricalInstallments = _installments.Count > 0;
        EnsurePaymentDatesNotBefore(billingDate, InstallmentCount, FirstInstallmentDueDate, CashDueDate);
        
        if (!hasHistoricalInstallments)
            EnsureScheduleValid(InstallmentCount, FirstInstallmentDueDate, InstallmentIntervalDays, CashDueDate, Amount);

        Invoice = new Invoice(Id, invoiceNumber.Trim(), billingDate);
        if (!hasHistoricalInstallments)
            RebuildInstallments();
        return Invoice;
    }

    public void RemoveInstallmentPlan(DateOnly cashDueDate)
    {
        ConfigurePaymentTerms(1, null, 0, cashDueDate);
    }

    /// <summary>A venda permanece no histórico, com itens e nota, mas sem parcelas a receber.</summary>
    public void Cancel()
    {
        EnsureNotCancelled();
        if (_installments.Any(installment => installment.IsPaid))
            throw new DomainException(
                "Não é possível cancelar uma venda que possui parcelas pagas. Desmarque os pagamentos antes.");

        _installments.Clear();
        CancelledAt = DateTimeOffset.UtcNow;
    }

    public void EnsureNotCancelled()
    {
        if (IsCancelled)
            throw new DomainException("Esta venda está cancelada.");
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
        decimal amount = CalculateAmount(TypeSale, items, IsFullLoad);
        if (amount > 9_999_999_999.99m)
            throw new DomainException("O valor total da venda excede o limite permitido.");

        decimal totalWeight = CalculateWeight(items);
        foreach (SaleItem item in items)
            item.AssignToSale(Id, item.PriceFor(totalWeight, IsFullLoad));

        _items.Clear();
        _items.AddRange(items);
        TotalWeightKg = totalWeight;
        Amount = amount;
    }

    private void RebuildInstallments()
    {
        if (Invoice is null)
            return;
        EnsureScheduleValid(
            InstallmentCount,
            FirstInstallmentDueDate,
            InstallmentIntervalDays,
            CashDueDate,
            Amount);

        _installments.Clear();
        decimal regularValue = decimal.Floor(Amount / InstallmentCount * 100m) / 100m;
        for (int index = 0; index < InstallmentCount; index++)
        {
            decimal value = index == InstallmentCount - 1
                ? Amount - regularValue * (InstallmentCount - 1)
                : regularValue;
            DateOnly dueDate = InstallmentCount == 1
                ? CashDueDate ?? Invoice.BillingDate
                : FirstInstallmentDueDate!.Value.AddDays(
                    (int)((long)InstallmentIntervalDays * index));
            var installment = new Installment(
                index + 1,
                dueDate,
                value);
            installment.AssignToSale(Id);
            _installments.Add(installment);
        }
    }

    private static void EnsureScheduleValid(
        int installmentCount,
        DateOnly? firstInstallmentDueDate,
        int installmentIntervalDays,
        DateOnly? cashDueDate,
        decimal amount)
    {
        if (amount <= 0)
            throw new DomainException("Não é possível gerar recebíveis para uma venda sem valor.");
        if (cashDueDate.HasValue && cashDueDate.Value == default)
            throw new DomainException("A data do pagamento à vista é inválida.");

        if (installmentCount > 1)
        {
            if (!firstInstallmentDueDate.HasValue)
                throw new DomainException("A data da primeira parcela é obrigatória.");
            long lastDueOffset = (long)installmentIntervalDays * (installmentCount - 1);
            if (lastDueOffset > DateOnly.MaxValue.DayNumber - firstInstallmentDueDate.Value.DayNumber)
                throw new DomainException("Os prazos de pagamento excedem o limite de data permitido.");
        }

        decimal regularValue = decimal.Floor(amount / installmentCount * 100m) / 100m;
        if (regularValue <= 0)
            throw new DomainException("O valor da venda não permite essa quantidade de parcelas.");
    }

    private static void EnsurePaymentDatesNotBefore(
        DateOnly minimumPaymentDate,
        int installmentCount,
        DateOnly? firstInstallmentDueDate,
        DateOnly? cashDueDate)
    {
        DateOnly? firstDueDate = installmentCount > 1 ? firstInstallmentDueDate : cashDueDate;
        if (firstDueDate.HasValue && firstDueDate.Value < minimumPaymentDate)
            throw new DomainException("A data do pagamento não pode ser anterior à data de faturamento.");
    }

    /// <summary>Valor e peso que uma venda com esses itens teria, pelas mesmas regras de preço.</summary>
    public static (decimal Amount, decimal TotalWeightKg) Quote(
        TypeSale typeSale,
        IReadOnlyCollection<SaleItem> items,
        bool isFullLoad)
    {
        decimal amount = CalculateAmount(typeSale, items, isFullLoad);
        if (amount > 9_999_999_999.99m)
            throw new DomainException("O valor total excede o limite permitido.");
        return (amount, CalculateWeight(items));
    }

    private static decimal CalculateWeight(IEnumerable<SaleItem> items) =>
        items.Sum(item => item.TotalWeightKg);

    private static decimal CalculateAmount(TypeSale typeSale, IReadOnlyCollection<SaleItem> items, bool isFullLoad)
    {
        if (typeSale == TypeSale.FREE_SAMPLE)
            return 0m;
        decimal totalWeight = CalculateWeight(items);
        if (!isFullLoad && items.Min(item => item.FullLoadFromKg) is { } limit && totalWeight >= limit)
            throw new DomainException(
                $"O pedido tem {totalWeight.ToString("#,0.###", Brazil)} kg e passa do teto das faixas de peso. " +
                "Marque \"Carga fechada\".");
        return items.Sum(item => item.Quantity * item.PriceFor(totalWeight, isFullLoad));
    }

    private static decimal CalculateCommission(TypeSale typeSale, decimal amount, decimal commissionPercentage)
    {
        if (typeSale == TypeSale.FREE_SAMPLE)
            return 0m;
        return Math.Round(amount * (commissionPercentage / 100m), 2, MidpointRounding.AwayFromZero);
    }
}