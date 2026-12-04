using System.Reflection.Metadata;
using Memo.Application.Common.CQRS;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Sellers.Commands.Create;

internal sealed class CreateSellerCommandHandler(
    ISellerRepository repository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateSellerCommand, Guid>
{
    public async Task<Guid> HandleAsync(CreateSellerCommand request, CancellationToken ct)
    {
        Seller seller = new Seller(request.Name, request.Login, request.Password);
        
        // Um registro idêntico excluído é restaurado em vez de duplicado.
        Seller? deleted = await repository.GetDeletedByLoginAsync(seller.Login, ct);
        if (deleted is null)
        {
            repository.Add(seller);
        }
        else
        {
            deleted.Update(seller.Name, seller.Login, seller.Password);
            deleted.Restore();
            seller = deleted;
        }

        await unitOfWork.SaveChangesAsync(ct);

        return seller.Id;
    }
}