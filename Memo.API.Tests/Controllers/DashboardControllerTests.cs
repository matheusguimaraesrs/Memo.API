using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Memo.API.Controllers;
using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Queries.GetSalesCashFlow;
using Memo.Application.Features.Dashboard.Responses;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Memo.API.Tests.Controllers;

public sealed class DashboardControllerTests
{
    [Fact]
    public async Task GetSalesCashFlow_ReturnsEntriesAndForwardsCancellationToken()
    {
        IMediator mediator = Substitute.For<IMediator>();
        var expected = new List<SaleCashFlowEntryResponse>
        {
            new(Guid.NewGuid(), 1, new DateOnly(2026, 12, 3), 100m, 10m, false, null),
        };
        mediator.SendAsync(Arg.Any<GetSalesCashFlowQuery>(), Arg.Any<CancellationToken>())
            .Returns(expected);
        var controller = new DashboardController(mediator);
        using var cancellationSource = new CancellationTokenSource();

        ActionResult<IReadOnlyList<SaleCashFlowEntryResponse>> result =
            await controller.GetSalesCashFlow(cancellationSource.Token);

        result.Result.Should().BeOfType<OkObjectResult>()
            .Which.Value.Should().BeSameAs(expected);
        await mediator.Received(1).SendAsync(
            new GetSalesCashFlowQuery(),
            cancellationSource.Token);
    }
}
