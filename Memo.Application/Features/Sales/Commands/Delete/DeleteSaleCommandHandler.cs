using Memo.Application.Common.CQRS;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Sales.Commands.Delete;

internal sealed class DeleteSaleCommandHandler(
    ISaleRepository repository,
    IUnitOfWork unitOfWork) : IRequestHandler<DeleteSaleCommand, Guid>
{
    public async Task<Guid> HandleAsync(DeleteSaleCommand request, CancellationToken ct)
    {
        Sale? sale = await repository.GetByIdAsync(request.Id, ct);
        if (sale is null)
            throw new EntityNotFoundException<Sale>();

        sale.EnsureCanBeDeleted();
        repository.Delete(sale);
        await unitOfWork.SaveChangesAsync(ct);

        return sale.Id;
    }
}
