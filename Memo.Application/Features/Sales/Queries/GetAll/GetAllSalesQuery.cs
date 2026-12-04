using Memo.Application.Common.CQRS;
using Memo.Application.Features.Sales.Responses;
using Memo.Domain.Common;

namespace Memo.Application.Features.Sales.Queries.GetAll;

/// <summary>As datas filtram a data da venda, incluindo os extremos.</summary>
public sealed record GetAllSalesQuery(int Page, int PageSize, DateOnly? From = null, DateOnly? To = null)
    : IRequest<PagedList<SaleResponse>>;
