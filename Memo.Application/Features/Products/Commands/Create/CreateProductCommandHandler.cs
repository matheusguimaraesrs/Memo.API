using Memo.Application.Common.CQRS;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Products.Commands.Create;

internal sealed class CreateProductCommandHandler(
    IProductRepository repository,
    ICompanyRepository companyRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<CreateProductCommand, Guid>
{
    public async Task<Guid> HandleAsync(CreateProductCommand request, CancellationToken ct)
    {
        Guid companyId = request.CompanyId!.Value;
        Company? company = await companyRepository.GetByIdAsync(companyId, ct);
        
        if (company is null)
            throw new EntityNotFoundException<Company>();

        if (await repository.CodeExistsAsync(companyId, request.Code, null, ct))
            throw new DomainException("Já existe um produto com este código nesta empresa.");

        Product product = new Product(
            request.Code,
            request.Line,
            request.Name,
            request.Description,
            request.WeightKg,
            companyId);

        // Um registro idêntico excluído é restaurado em vez de duplicado.
        Product? deleted = await repository.GetDeletedByCodeAsync(companyId, product.Code, ct);
        if (deleted is null)
        {
            repository.Add(product);
        }
        else
        {
            deleted.Update(request.Code, request.Line, request.Name, request.Description, request.WeightKg, companyId);
            deleted.Restore();
            product = deleted;
        }

        await unitOfWork.SaveChangesAsync(ct);

        return product.Id;
    }
}