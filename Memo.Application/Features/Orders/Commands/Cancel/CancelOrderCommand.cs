using Memo.Application.Common.CQRS;

namespace Memo.Application.Features.Orders.Commands.Cancel;

public sealed record CancelOrderCommand(Guid Id) : IRequest<Guid>;
