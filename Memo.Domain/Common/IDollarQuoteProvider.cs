namespace Memo.Domain.Common;

public sealed record DollarQuote(
    decimal Bid,
    decimal Ask,
    decimal High,
    decimal Low,
    decimal PercentChange,
    DateTimeOffset QuotedAt);

public interface IDollarQuoteProvider
{
    Task<DollarQuote> GetAsync(CancellationToken ct);
}
