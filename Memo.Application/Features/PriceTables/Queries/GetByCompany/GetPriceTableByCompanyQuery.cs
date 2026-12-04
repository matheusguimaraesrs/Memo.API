using Memo.Application.Common.CQRS;
using Memo.Application.Features.PriceTables.Responses;

namespace Memo.Application.Features.PriceTables.Queries.GetByCompany;

public sealed record GetPriceTableByCompanyQuery(Guid CompanyId) : IRequest<PriceTableResponse>;
