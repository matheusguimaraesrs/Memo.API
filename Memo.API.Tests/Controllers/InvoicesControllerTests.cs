using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Memo.API.Controllers;
using Memo.API.Contracts.Invoices;
using Memo.Application.Common.CQRS;
using Memo.Application.Features.Invoices.Commands.Register;
using Memo.Application.Features.Invoices.Responses;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Memo.API.Tests.Controllers;

public sealed class InvoicesControllerTests
{
    private readonly IMediator _mediator = Substitute.For<IMediator>();

    [Fact]
    public async Task Register_ReturnsCreatedAtInvoiceForSale()
    {
        Guid saleId = Guid.NewGuid();
        var response = new InvoiceResponse(
            Guid.NewGuid(),
            saleId,
            "NF/EXT-123",
            new DateOnly(2020, 12, 1));
        _mediator.SendAsync(
                Arg.Any<RegisterInvoiceCommand>(),
                Arg.Any<CancellationToken>())
            .Returns(response);

        var controller = new InvoicesController(_mediator);
        var result = await controller.Register(
            saleId,
            new RegisterInvoiceRequest(response.InvoiceNumber, response.BillingDate),
            CancellationToken.None);

        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.ActionName.Should().Be(nameof(InvoicesController.GetBySaleId));
        createdResult.RouteValues.Should().ContainKey("saleId").WhoseValue.Should().Be(saleId);
        createdResult.Value.Should().BeSameAs(response);
        await _mediator.Received(1).SendAsync(
            new RegisterInvoiceCommand(saleId, response.InvoiceNumber, response.BillingDate),
            Arg.Any<CancellationToken>());
    }
}
