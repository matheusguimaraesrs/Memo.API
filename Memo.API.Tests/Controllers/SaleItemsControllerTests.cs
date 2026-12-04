using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Memo.API.Controllers;
using Memo.Application.Common.CQRS;
using Memo.Application.Features.SaleItems.Queries.GetBySaleId;
using Memo.Application.Features.SaleItems.Responses;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Memo.API.Tests.Controllers;

public sealed class SaleItemsControllerTests
{
    private readonly IMediator _mediator = Substitute.For<IMediator>();
    private readonly SaleItemsController _controller;

    public SaleItemsControllerTests()
    {
        _controller = new SaleItemsController(_mediator);
    }

    [Fact]
    public async Task GetBySaleId_Should_Return_Ok_And_Forward_Sale_Id()
    {
        Guid saleId = Guid.NewGuid();
        IReadOnlyList<SaleItemResponse> response =
        [
            new SaleItemResponse(
                Guid.NewGuid(), Guid.NewGuid(), 2, 15m, "1", "5kg", "Produto", 25m, [0m], [15m], 12m)
        ];
        _mediator.SendAsync(
                Arg.Any<GetSaleItemsBySaleIdQuery>(),
                Arg.Any<CancellationToken>())
            .Returns(response);

        var result = await _controller.GetBySaleId(saleId);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeSameAs(response);
        await _mediator.Received(1).SendAsync(
            new GetSaleItemsBySaleIdQuery(saleId),
            Arg.Any<CancellationToken>());
    }
}
