using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Responses;

namespace Memo.Application.Features.Dashboard.Queries.GetCustomerLocations;

public sealed record GetCustomerLocationsQuery : IRequest<IReadOnlyList<CustomerLocationResponse>>;
