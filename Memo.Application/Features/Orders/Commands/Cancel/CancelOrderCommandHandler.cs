using Memo.Application.Common.CQRS;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Orders.Commands.Cancel;

internal sealed class CancelOrderCommandHandler(IOrderRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<CancelOrderCommand, Guid>
{
    public async Task<Guid> HandleAsync(CancelOrderCommand request, CancellationToken ct)
    {
        Order order = await repository.GetByIdAsync(request.Id, ct) ?? throw new EntityNotFoundException<Order>();
        order.Cancel();
        await unitOfWork.SaveChangesAsync(ct);
        return order.Id;
    }
}
