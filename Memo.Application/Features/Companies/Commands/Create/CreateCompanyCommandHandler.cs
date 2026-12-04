using Memo.Application.Common.CQRS;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Companies.Commands.Create;

internal sealed class CreateCompanyCommandHandler(
    ICompanyRepository repository,
    IUnitOfWork unitOfWork) 
    : IRequestHandler<CreateCompanyCommand, Guid>
{
    public async Task<Guid> HandleAsync(CreateCompanyCommand request, CancellationToken ct)
    {
        Company company = new Company(request.Name, request.CommissionPercentage!.Value);

        // Um registro idêntico excluído é restaurado em vez de duplicado.
        Company? deleted = await repository.GetDeletedByNameAsync(company.Name, ct);
        if (deleted is null)
        {
            repository.Add(company);
        }
        else
        {
            deleted.Update(company.Name, company.CommissionPercentage);
            deleted.Restore();
            company = deleted;
        }

        await unitOfWork.SaveChangesAsync(ct);
        
        return company.Id;
    }
}