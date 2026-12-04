using Memo.Application.Common.CQRS;
using Memo.Domain.Common;

namespace Memo.Application.Features.ExchangeRates.Queries.GetDollarQuote;

public sealed record GetDollarQuoteQuery : IRequest<DollarQuote>;
