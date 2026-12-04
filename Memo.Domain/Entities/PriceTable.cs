using Memo.Domain.Common;
using Memo.Domain.Exceptions;
using Memo.Domain.ValueObjects;

namespace Memo.Domain.Entities;

/// <summary>Tabela de preços vigente de uma empresa.</summary>
public sealed class PriceTable : AuditableEntity
{
    private readonly List<PriceTableItem> _items = [];

    public Guid CompanyId { get; private set; }
    public string Name { get; private set; } = null!;
    public DateOnly ReferenceMonth { get; private set; }
    public decimal[] TierStartsKg { get; private set; } = [];
    /// <summary>Peso a partir do qual o pedido só pode ser carga fechada; nulo se a última faixa não tem teto.</summary>
    public decimal? FullLoadFromKg { get; private set; }
    /// <summary>Indica se a empresa trabalha com preço de carga fechada.</summary>
    public bool HasFullLoad { get; private set; }
    public IReadOnlyCollection<PriceTableItem> Items => _items.AsReadOnly();

    private PriceTable() { }

    public PriceTable(
        Guid companyId,
        string name,
        DateOnly referenceMonth,
        IReadOnlyList<decimal> tierStartsKg,
        IReadOnlyCollection<PriceTableEntry> entries,
        decimal? fullLoadFromKg = null,
        bool hasFullLoad = true)
    {
        if (companyId == Guid.Empty)
            throw new DomainException("A empresa é obrigatória.");
        CompanyId = companyId;
        Update(name, referenceMonth, tierStartsKg, entries, fullLoadFromKg, hasFullLoad);
    }

    public void Update(
        string name,
        DateOnly referenceMonth,
        IReadOnlyList<decimal> tierStartsKg,
        IReadOnlyCollection<PriceTableEntry> entries,
        decimal? fullLoadFromKg = null,
        bool hasFullLoad = true)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
            throw new DomainException("O nome da tabela é obrigatório e deve ter no máximo 100 caracteres.");
        if (referenceMonth == default)
            throw new DomainException("O mês de referência é obrigatório.");
        PriceSchedule.ValidateTierStarts(tierStartsKg);
        PriceSchedule.ValidateFullLoadFrom(tierStartsKg, fullLoadFromKg);
        if (entries is null || entries.Any(entry => entry is null || entry.ProductId == Guid.Empty))
            throw new DomainException("Os itens da tabela são inválidos.");
        if (entries.Select(entry => entry.ProductId).Distinct().Count() != entries.Count)
            throw new DomainException("Cada produto só pode aparecer uma vez na tabela.");

        if (!hasFullLoad && fullLoadFromKg is not null)
            throw new DomainException("O teto só pode ser usado com carga fechada habilitada.");
        if (hasFullLoad && entries.Any(entry => entry.FullLoadPrice is null))
            throw new DomainException("Informe o preço de carga fechada de cada produto.");

        // Valida todos os preços antes de alterar qualquer estado.
        var schedules = entries.ToDictionary(
            entry => entry.ProductId,
            entry => new PriceSchedule(
                tierStartsKg, entry.TierPrices, hasFullLoad ? entry.FullLoadPrice : null, fullLoadFromKg));

        Name = name.Trim();
        ReferenceMonth = new DateOnly(referenceMonth.Year, referenceMonth.Month, 1);
        TierStartsKg = tierStartsKg.ToArray();
        FullLoadFromKg = fullLoadFromKg;
        HasFullLoad = hasFullLoad;

        _items.RemoveAll(item => !schedules.ContainsKey(item.ProductId));
        foreach ((Guid productId, PriceSchedule schedule) in schedules)
        {
            PriceTableItem? current = _items.FirstOrDefault(item => item.ProductId == productId);
            if (current is null)
                _items.Add(new PriceTableItem(Id, productId, schedule));
            else
                current.SetPrices(schedule);
        }
    }

    /// <summary>Traz de volta preços excluídos, para serem reaproveitados na próxima atualização.</summary>
    public void RestoreItems(IReadOnlyCollection<PriceTableItem> deletedItems)
    {
        foreach (PriceTableItem item in deletedItems)
        {
            if (item.PriceTableId != Id)
                throw new DomainException("O item pertence a outra tabela de preços.");
            item.Restore();
            // O EF pode já ter anexado o item à coleção ao carregá-lo.
            if (!_items.Contains(item))
                _items.Add(item);
        }
    }

    public PriceSchedule? FindSchedule(Guid productId)
    {
        PriceTableItem? item = _items.FirstOrDefault(entry => entry.ProductId == productId);
        return item is null ? null : new PriceSchedule(TierStartsKg, item.TierPrices, item.FullLoadPrice, FullLoadFromKg);
    }
}

public sealed record PriceTableEntry(Guid ProductId, IReadOnlyList<decimal> TierPrices, decimal? FullLoadPrice);
