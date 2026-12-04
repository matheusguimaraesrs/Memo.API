using Memo.Application.Common.CQRS;
using Memo.Domain.Common;

namespace Memo.Application.Features.ExchangeRates.Queries.GetDollarQuote;

internal sealed class GetDollarQuoteQueryHandler(IDollarQuoteProvider provider)
    : IRequestHandler<GetDollarQuoteQuery, DollarQuote>
{
    public Task<DollarQuote> HandleAsync(GetDollarQuoteQuery request, CancellationToken ct) =>
        provider.GetAsync(ct);
}
