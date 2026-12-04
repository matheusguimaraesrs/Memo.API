using Memo.Application.Common.CQRS;

namespace Memo.Application.Features.Sales.Commands.Cancel;

public sealed record CancelSaleCommand(Guid Id) : IRequest<Guid>;
