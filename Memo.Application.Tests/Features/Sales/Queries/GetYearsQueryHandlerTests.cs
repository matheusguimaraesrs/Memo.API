using FluentAssertions;
using Memo.Application.Features.Sales.Queries.GetYears;
using Memo.Domain.Common;
using Memo.Domain.IRepositories;
using NSubstitute;
using Xunit;

namespace Memo.Application.Tests.Features.Sales.Queries;

public sealed class GetYearsQueryHandlerTests
{
    [Fact]
    public async Task HandleAsync_ReturnsRecordedYearsAndTheCurrentOneNewestFirst()
    {
        int current = BusinessCalendar.Today.Year;
        ISaleRepository repository = Substitute.For<ISaleRepository>();
        repository.GetYearsAsync(Arg.Any<CancellationToken>()).Returns(new[] { current - 2, current - 1 });

        IReadOnlyList<int> result = await new GetSaleYearsQueryHandler(repository)
            .HandleAsync(new GetSaleYearsQuery(), CancellationToken.None);

        result.Should().Equal(current, current - 1, current - 2);
    }
}
