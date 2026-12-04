using FluentAssertions;
using Memo.Application.Features.Dashboard.Queries.GetCustomerLocations;
using Memo.Application.Features.Dashboard.Responses;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;
using Memo.Domain.ValueObjects;
using NSubstitute;
using Xunit;

namespace Memo.Application.Tests.Features.Dashboard;

public sealed class GetCustomerLocationsQueryHandlerTests
{
    [Fact]
    public async Task HandleAsync_CountsCustomersByStateCityAndNeighborhood()
    {
        ICustomerRepository customers = Substitute.For<ICustomerRepository>();
        customers.GetAllAsync(Arg.Any<CancellationToken>()).Returns(new[]
        {
            CustomerAt("Copacabana", "Rio de Janeiro", BrazilianState.RJ),
            CustomerAt(" Copacabana ", "Rio de Janeiro", BrazilianState.RJ),
            CustomerAt("Centro", "São Paulo", BrazilianState.SP),
        });

        IReadOnlyList<CustomerLocationResponse> result = await new GetCustomerLocationsQueryHandler(customers)
            .HandleAsync(new GetCustomerLocationsQuery(), CancellationToken.None);

        result.Should().Equal(
            new CustomerLocationResponse(BrazilianState.RJ, "Rio de Janeiro", "Copacabana", 2),
            new CustomerLocationResponse(BrazilianState.SP, "São Paulo", "Centro", 1));
    }

    private static Customer CustomerAt(string neighborhood, string city, BrazilianState state) =>
        new("Cliente", "11222333000181", "21987654321",
            new Address("01001000", "100", "Rua Principal", neighborhood, city, state));
}
