using Memo.Application.Common.CQRS;
using Memo.Application.Features.Products.Responses;
using Memo.Domain.Common;

namespace Memo.Application.Features.Products.Queries.GetAll;

public sealed record GetAllProductsQuery(
    int Page,
    int PageSize,
    string? Search = null,
    Guid? CompanyId = null,
    string? Line = null) : IRequest<PagedList<ProductResponse>>;