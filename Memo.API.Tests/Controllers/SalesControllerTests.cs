using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Memo.API.Controllers;
using Memo.Application.Common.CQRS;
using Memo.Application.Features.Sales.Commands;
using Memo.Application.Features.Sales.Commands.Create;
using Memo.Application.Features.Sales.Commands.Delete;
using Memo.Application.Features.Sales.Commands.Update;
using Memo.Application.Features.Sales.Queries.GetAll;
using Memo.Application.Features.Sales.Queries.GetById;
using Memo.Application.Features.Sales.Responses;
using Memo.Domain.Common;
using Memo.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Memo.API.Tests.Controllers;

public sealed class SalesControllerTests
{
    private readonly IMediator _mediator = Substitute.For<IMediator>();
    private readonly SalesController _controller;

    public SalesControllerTests()
    {
        _controller = new SalesController(_mediator);
    }

    [Fact]
    public async Task GetAllPaged_Should_Return_Ok_And_Forward_Pagination()
    {
        var response = new PagedList<SaleResponse>([], 2, 25, 30);
        _mediator.SendAsync(Arg.Any<GetAllSalesQuery>(), Arg.Any<CancellationToken>())
            .Returns(response);

        var result = await _controller.GetAllPaged(2, 25);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeSameAs(response);
        await _mediator.Received(1).SendAsync(
            new GetAllSalesQuery(2, 25),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetById_Should_Return_Ok_And_Forward_Id()
    {
        Guid id = Guid.NewGuid();
        var response = new SaleResponse(
            id,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            100m,
            10m,
            1,
            null,
            0,
            null,
            null,
            false,
            false,
            false,
            false,
            50m, false);
        _mediator.SendAsync(Arg.Any<GetSaleByIdQuery>(), Arg.Any<CancellationToken>())
            .Returns(response);

        var result = await _controller.GetById(id);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeSameAs(response);
        await _mediator.Received(1).SendAsync(
            new GetSaleByIdQuery(id),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_Should_Return_CreatedAtAction_With_Created_Id()
    {
        Guid id = Guid.NewGuid();
        var command = new CreateSaleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(Guid.NewGuid(), 2)]);
        _mediator.SendAsync(command, Arg.Any<CancellationToken>()).Returns(id);

        var result = await _controller.Create(command);

        var createdResult = result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.ActionName.Should().Be(nameof(SalesController.GetById));
        createdResult.RouteValues.Should().ContainKey("id").WhoseValue.Should().Be(id);
        createdResult.Value.Should().Be(id);
        await _mediator.Received(1).SendAsync(command, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_Should_Use_Route_Id_And_Return_NoContent()
    {
        Guid id = Guid.NewGuid();
        var command = new UpdateSaleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(Guid.NewGuid(), 2)]);

        var result = await _controller.Update(id, command);

        result.Should().BeOfType<NoContentResult>();
        await _mediator.Received(1).SendAsync(
            command with { Id = id },
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_Should_Forward_Id_And_Cancellation_Token()
    {
        Guid id = Guid.NewGuid();
        using var cancellationSource = new CancellationTokenSource();

        var result = await _controller.Delete(id, cancellationSource.Token);

        result.Should().BeOfType<NoContentResult>();
        await _mediator.Received(1).SendAsync(
            new DeleteSaleCommand(id),
            cancellationSource.Token);
    }
}
