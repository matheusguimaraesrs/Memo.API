using Memo.Application.Common.CQRS;

namespace Memo.Application.Features.Sales.Commands.Delete;

public sealed record DeleteSaleCommand(Guid Id) : IRequest<Guid>;
