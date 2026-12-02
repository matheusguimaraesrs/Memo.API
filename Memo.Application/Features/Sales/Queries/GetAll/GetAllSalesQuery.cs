using Memo.Application.Common.CQRS;
using Memo.Application.Features.Sales.Responses;
using Memo.Domain.Common;

namespace Memo.Application.Features.Sales.Queries.GetAll;

public sealed record GetAllSalesQuery(int Page, int PageSize) : IRequest<PagedList<SaleResponse>>;
