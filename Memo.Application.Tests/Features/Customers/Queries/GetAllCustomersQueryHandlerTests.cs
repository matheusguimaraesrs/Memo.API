using FluentAssertions;
using Memo.Application.Features.Customers.Queries.GetAll;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;
using Memo.Domain.ValueObjects;
using NSubstitute;

namespace Memo.Application.Tests.Features.Customers.Queries;

public sealed class GetAllCustomersQueryHandlerTests
{
    private readonly ICustomerRepository _repository = Substitute.For<ICustomerRepository>();
    private readonly GetAllCustomersQueryHandler _handler;

    public GetAllCustomersQueryHandlerTests()
    {
        _handler = new GetAllCustomersQueryHandler(_repository);
    }

    [Fact]
    public async Task HandleAsync_WhenCustomersExist()
    {
        List<Customer> customers =
        [
            new("Customer One", "11222333000181", "21987654321", new Address(
                "01001000", "100", "Street One", "Neighborhood One", "São Paulo", BrazilianState.SP)),
            new("Customer Two", "12ABC34501DE35", "21987654321", new Address(
                "80010000", "200", "Street Two", "Neighborhood Two", "Curitiba", BrazilianState.PR))
        ];
        _repository.GetPagedAsync(1, 10, Arg.Any<CancellationToken>())
            .Returns(new PagedList<Customer>(customers, 1, 10, 12));

        var result = await _handler.HandleAsync(
            new GetAllCustomersQuery(1, 10),
            CancellationToken.None);

        result.Items.Should().HaveCount(2);
        result.Items.Select(value => value.Name)
            .Should().Contain(["Customer One", "Customer Two"]);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(10);
        result.TotalItems.Should().Be(12);
        result.TotalPages.Should().Be(2);
        await _repository.Received(1).GetPagedAsync(1, 10, Arg.Any<CancellationToken>());
    }
}
