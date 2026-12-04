using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Responses;
using Memo.Domain.Entities;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Dashboard.Queries.GetCustomerLocations;

internal sealed class GetCustomerLocationsQueryHandler(ICustomerRepository customerRepository)
    : IRequestHandler<GetCustomerLocationsQuery, IReadOnlyList<CustomerLocationResponse>>
{
    public async Task<IReadOnlyList<CustomerLocationResponse>> HandleAsync(
        GetCustomerLocationsQuery request,
        CancellationToken ct)
    {
        IReadOnlyList<Customer> customers = await customerRepository.GetAllAsync(ct);

        return customers
            .GroupBy(customer => (
                customer.Address.State,
                City: customer.Address.City.Trim(),
                Neighborhood: customer.Address.Neighborhood.Trim()))
            .Select(group => new CustomerLocationResponse(
                group.Key.State,
                group.Key.City,
                group.Key.Neighborhood,
                group.Count()))
            .OrderBy(location => location.State.ToString())
            .ThenBy(location => location.City)
            .ThenBy(location => location.Neighborhood)
            .ToArray();
    }
}
