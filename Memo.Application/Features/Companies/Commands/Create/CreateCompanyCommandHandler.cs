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

        repository.Add(company);
        await unitOfWork.SaveChangesAsync(ct);
        
        return company.Id;
    }
}