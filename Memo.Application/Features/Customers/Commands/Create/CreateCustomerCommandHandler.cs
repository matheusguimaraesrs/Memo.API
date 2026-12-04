using Memo.Application.Common.CQRS;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.IRepositories;
using Memo.Domain.ValueObjects;

namespace Memo.Application.Features.Customers.Commands.Create;

internal sealed class CreateCustomerCommandHandler(
    ICustomerRepository repository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateCustomerCommand, Guid>
{
    public async Task<Guid> HandleAsync(CreateCustomerCommand request, CancellationToken ct)
    {
        Address address = AddressMapper.ToDomain(request.Address);
        Customer customer = new Customer(request.Name, request.Cnpj, request.Contact, address);

        // Um registro idêntico excluído é restaurado em vez de duplicado.
        Customer? deleted = await repository.GetDeletedByCnpjAsync(customer.Cnpj!, ct);
        if (deleted is null)
        {
            repository.Add(customer);
        }
        else
        {
            deleted.Update(request.Name, request.Cnpj, request.Contact, address);
            deleted.Restore();
            customer = deleted;
        }

        await unitOfWork.SaveChangesAsync(ct);

        return customer.Id;
    }
}