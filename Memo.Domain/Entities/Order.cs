using Memo.Domain.Common;
using Memo.Domain.Enums;
using Memo.Domain.Exceptions;

namespace Memo.Domain.Entities;

/// <summary>
/// Pedido ainda não faturado. Os preços seguem a tabela vigente e só são fixados na venda,
/// criada no faturamento.
/// </summary>
public sealed class Order : AuditableEntity
{
    private readonly List<OrderItem> _items = [];

    public Guid CustomerId { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid SellerId { get; private set; }
    public DateTime OrderDate { get; private set; }
    public TypeSale TypeSale { get; private set; }
    public bool IsFullLoad { get; private set; }
    public OrderStatus Status { get; private set; }
    public Guid? SaleId { get; private set; }
    public decimal Amount { get; private set; }
    public decimal TotalWeightKg { get; private set; }
    public int InstallmentCount { get; private set; } = 1;
    public DateOnly? FirstInstallmentDueDate { get; private set; }
    public int InstallmentIntervalDays { get; private set; }
    public DateOnly? CashDueDate { get; private set; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    private Order() { }

    public Order(
        Guid customerId,
        Guid companyId,
        Guid sellerId,
        DateTime orderDate,
        TypeSale typeSale,
        IReadOnlyCollection<SaleItem> lines,
        bool isFullLoad = false)
    {
        Apply(customerId, companyId, sellerId, orderDate, typeSale, lines, isFullLoad);
    }

    public void Update(
        Guid customerId,
        Guid companyId,
        Guid sellerId,
        DateTime orderDate,
        TypeSale typeSale,
        IReadOnlyCollection<SaleItem> lines,
        bool isFullLoad = false)
    {
        EnsureOpen();
        Apply(customerId, companyId, sellerId, orderDate, typeSale, lines, isFullLoad);
    }

    /// <summary>Condição de pagamento combinada; é confirmada no faturamento.</summary>
    public void SetPaymentTerms(
        int installmentCount,
        DateOnly? firstInstallmentDueDate,
        int installmentIntervalDays,
        DateOnly? cashDueDate)
    {
        EnsureOpen();
        if (installmentCount is < 1 or > 12)
            throw new DomainException("A quantidade de parcelas deve estar entre 1 e 12.");
        if (installmentCount > 1 && (installmentIntervalDays <= 0 || !firstInstallmentDueDate.HasValue))
            throw new DomainException("Informe o vencimento da primeira parcela e o intervalo entre parcelas.");
        if (installmentCount > 1 && TypeSale == TypeSale.FREE_SAMPLE)
            throw new DomainException("Não é possível parcelar uma amostra grátis.");
        DateOnly? firstDueDate = installmentCount > 1 ? firstInstallmentDueDate : cashDueDate;
        if (firstDueDate < DateOnly.FromDateTime(OrderDate))
            throw new DomainException("O vencimento não pode ser anterior à data do pedido.");

        InstallmentCount = installmentCount;
        FirstInstallmentDueDate = installmentCount > 1 ? firstInstallmentDueDate : null;
        InstallmentIntervalDays = installmentCount > 1 ? installmentIntervalDays : 0;
        CashDueDate = installmentCount == 1 ? cashDueDate : null;
    }

    public void Cancel()
    {
        EnsureOpen();
        Status = OrderStatus.CANCELLED;
    }

    public void MarkBilled(Sale sale)
    {
        EnsureOpen();
        SaleId = sale.Id;
        Status = OrderStatus.BILLED;
        SyncWith(sale);
    }

    /// <summary>Mantém o pedido faturado igual à venda que ele gerou.</summary>
    public void SyncWith(Sale sale)
    {
        if (SaleId != sale.Id)
            throw new DomainException("A venda não pertence a este pedido.");

        CustomerId = sale.CustomerId;
        CompanyId = sale.CompanyId;
        SellerId = sale.SellerId;
        TypeSale = sale.TypeSale;
        IsFullLoad = sale.IsFullLoad;
        Amount = sale.Amount;
        TotalWeightKg = sale.TotalWeightKg;
        InstallmentCount = sale.InstallmentCount;
        FirstInstallmentDueDate = sale.FirstInstallmentDueDate;
        InstallmentIntervalDays = sale.InstallmentIntervalDays;
        CashDueDate = sale.CashDueDate;
        ReplaceItems(sale.Items.Select(item => new OrderItem(Id, item, item.UnitPrice)));
    }

    /// <summary>O cancelamento da venda gerada encerra também o pedido.</summary>
    public void CancelWithSale(Sale sale)
    {
        if (Status != OrderStatus.BILLED || SaleId != sale.Id)
            throw new DomainException("A venda não pertence a este pedido faturado.");
        Status = OrderStatus.CANCELLED;
    }

    /// <summary>Solta o vínculo quando uma venda já cancelada é excluída.</summary>
    public void UnlinkCancelledSale()
    {
        if (Status != OrderStatus.CANCELLED)
            throw new DomainException("Somente um pedido cancelado pode ser desvinculado da venda.");
        SaleId = null;
    }

    /// <summary>Volta a ficar em aberto quando a venda gerada é excluída.</summary>
    public void Reopen()
    {
        if (Status != OrderStatus.BILLED)
            throw new DomainException("Somente um pedido faturado pode ser reaberto.");
        SaleId = null;
        Status = OrderStatus.OPEN;
    }

    public void EnsureOpen()
    {
        if (Status == OrderStatus.BILLED)
            throw new DomainException("Este pedido já foi faturado.");
        if (Status == OrderStatus.CANCELLED)
            throw new DomainException("Este pedido está cancelado.");
    }

    private void Apply(
        Guid customerId,
        Guid companyId,
        Guid sellerId,
        DateTime orderDate,
        TypeSale typeSale,
        IReadOnlyCollection<SaleItem> lines,
        bool isFullLoad)
    {
        if (customerId == Guid.Empty)
            throw new DomainException("O cliente é obrigatório.");
        if (companyId == Guid.Empty)
            throw new DomainException("A empresa é obrigatória.");
        if (sellerId == Guid.Empty)
            throw new DomainException("O vendedor é obrigatório.");
        if (orderDate == default || orderDate > DateTime.UtcNow)
            throw new DomainException("A data do pedido é obrigatória e não pode ser futura.");
        if (!Enum.IsDefined(typeSale))
            throw new DomainException("O tipo de venda é inválido.");
        if (lines is null || lines.Count == 0 || lines.Any(line => line is null))
            throw new DomainException("O pedido deve possuir pelo menos um item.");

        // Valida as regras de preço antes de alterar qualquer estado.
        (decimal amount, decimal weight) = Sale.Quote(typeSale, lines, isFullLoad);
        List<OrderItem> items = lines
            .Select(line => new OrderItem(Id, line, line.PriceFor(weight, isFullLoad)))
            .ToList();

        CustomerId = customerId;
        CompanyId = companyId;
        SellerId = sellerId;
        OrderDate = orderDate;
        TypeSale = typeSale;
        IsFullLoad = isFullLoad;
        Amount = amount;
        TotalWeightKg = weight;
        ReplaceItems(items);
    }

    private void ReplaceItems(IEnumerable<OrderItem> items)
    {
        List<OrderItem> replacement = items.ToList();
        _items.Clear();
        _items.AddRange(replacement);
    }
}
