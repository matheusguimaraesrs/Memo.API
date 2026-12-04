using Memo.Application.Common.CQRS;

namespace Memo.Application.Features.Products.Queries.GetLines;

public sealed record GetProductLinesQuery(Guid? CompanyId = null) : IRequest<IReadOnlyList<string>>;
