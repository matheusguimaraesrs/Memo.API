using Memo.Domain.Common;
using Memo.Domain.ValueObjects;

namespace Memo.Domain.Entities;

public sealed class PriceTableItem : AuditableEntity
{
    public Guid PriceTableId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal[] TierPrices { get; private set; } = [];
    public decimal? FullLoadPrice { get; private set; }

    private PriceTableItem() { }

    internal PriceTableItem(Guid priceTableId, Guid productId, PriceSchedule schedule)
    {
        PriceTableId = priceTableId;
        ProductId = productId;
        SetPrices(schedule);
    }

    internal void SetPrices(PriceSchedule schedule)
    {
        if (!TierPrices.SequenceEqual(schedule.TierPrices))
            TierPrices = schedule.TierPrices.ToArray();
        FullLoadPrice = schedule.FullLoadPrice;
    }
}
