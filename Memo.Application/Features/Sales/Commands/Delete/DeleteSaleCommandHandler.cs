using Memo.Application.Common.CQRS;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Sales.Commands.Delete;

internal sealed class DeleteSaleCommandHandler(
    ISaleRepository repository,
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<DeleteSaleCommand, Guid>
{
    public async Task<Guid> HandleAsync(DeleteSaleCommand request, CancellationToken ct)
    {
        Sale? sale = await repository.GetByIdAsync(request.Id, ct);
        if (sale is null)
            throw new EntityNotFoundException<Sale>();

        sale.EnsureCanBeDeleted();
        repository.Delete(sale);
        Order? order = await orderRepository.GetBySaleIdAsync(sale.Id, ct);
        // O pedido que gerou a venda volta a ficar em aberto, a menos que já tenha sido cancelado com ela.
        if (sale.IsCancelled)
            order?.UnlinkCancelledSale();
        else
            order?.Reopen();
        await unitOfWork.SaveChangesAsync(ct);

        return sale.Id;
    }
}
