using Memo.Application.Common.CQRS;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Products.Commands.Update;

internal sealed class UpdateProductCommandHandler(
    IProductRepository repository,
    ICompanyRepository companyRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdateProductCommand, Guid>
{
    public async Task<Guid> HandleAsync(UpdateProductCommand request, CancellationToken ct)
    {
        Guid companyId = request.CompanyId!.Value;
        Company? company = await companyRepository.GetByIdAsync(companyId, ct);
        Product? product = await repository.GetByIdAsync(request.Id, ct);

        if (company is null)
            throw new EntityNotFoundException<Company>();
        if (product is null)
            throw new EntityNotFoundException<Product>();
        
        if (await repository.CodeExistsAsync(companyId, request.Code, product.Id, ct))
            throw new DomainException("Já existe um produto com este código nesta empresa.");

        product.Update(
            request.Code,
            request.Line,
            request.Name,
            request.Description,
            request.WeightKg,
            companyId);
        repository.Update(product);
        await unitOfWork.SaveChangesAsync(ct);

        return product.Id;
    }
}