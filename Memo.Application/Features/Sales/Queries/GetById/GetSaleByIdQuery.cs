using Memo.Application.Common.CQRS;
using Memo.Application.Features.Sales.Responses;

namespace Memo.Application.Features.Sales.Queries.GetById;

public sealed record GetSaleByIdQuery(Guid Id) : IRequest<SaleResponse>;
