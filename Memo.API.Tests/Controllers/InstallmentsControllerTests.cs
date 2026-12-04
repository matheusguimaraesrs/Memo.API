using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Memo.API.Controllers;
using Memo.Application.Common.CQRS;
using Memo.Application.Features.Installments.Commands.MarkUnpaid;
using Memo.Application.Features.Installments.Responses;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Memo.API.Tests.Controllers;

public sealed class InstallmentsControllerTests
{
    private readonly IMediator _mediator = Substitute.For<IMediator>();
    private readonly InstallmentsController _controller;

    public InstallmentsControllerTests()
    {
        _controller = new InstallmentsController(_mediator);
    }

    [Fact]
    public async Task MarkAsUnpaid_Should_Return_UpdatedInstallment()
    {
        Guid installmentId = Guid.NewGuid();
        var response = new InstallmentResponse(
            installmentId,
            Guid.NewGuid(),
            1,
            new DateOnly(2026, 12, 10),
            25m,
            false,
            null);
        _mediator.SendAsync(
                Arg.Any<UnmarkInstallmentPaidCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(response);

        var result = await _controller.MarkAsUnpaid(installmentId);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeSameAs(response);
        await _mediator.Received(1).SendAsync(
            new UnmarkInstallmentPaidCommand(installmentId),
            Arg.Any<CancellationToken>());
    }
}
