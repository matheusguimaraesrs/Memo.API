using Memo.Application.Common.CQRS;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Sales.Commands.Cancel;

internal sealed class CancelSaleCommandHandler(
    ISaleRepository repository,
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<CancelSaleCommand, Guid>
{
    public async Task<Guid> HandleAsync(CancelSaleCommand request, CancellationToken ct)
    {
        Sale? sale = await repository.GetByIdAsync(request.Id, ct);
        if (sale is null)
            throw new EntityNotFoundException<Sale>();

        sale.Cancel();
        repository.Update(sale);
        (await orderRepository.GetBySaleIdAsync(sale.Id, ct))?.CancelWithSale(sale);
        await unitOfWork.SaveChangesAsync(ct);

        return sale.Id;
    }
}
