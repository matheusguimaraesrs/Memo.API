using Memo.Application.Common.CQRS;
using Memo.Application.Features.Invoices.Commands.Register;
using Memo.Application.Features.Invoices.Queries.GetBySaleId;
using Memo.Application.Features.Invoices.Responses;
using Memo.API.Contracts.Invoices;
using Microsoft.AspNetCore.Mvc;

namespace Memo.API.Controllers;

[ApiController]
[Route("api/invoices")]
public sealed class InvoicesController(IMediator mediator) : ControllerBase
{
    [HttpGet("sale/{saleId:guid}")]
    [EndpointSummary("Obter nota fiscal do pedido")]
    [EndpointDescription("Retorna os dados da nota fiscal registrada para o pedido.")]
    [ProducesResponseType<InvoiceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InvoiceResponse>> GetBySaleId(Guid saleId, CancellationToken ct)
    {
        InvoiceResponse response = await mediator.SendAsync(new GetInvoiceBySaleIdQuery(saleId), ct);
        return Ok(response);
    }

    [HttpPost("sale/{saleId:guid}")]
    [EndpointSummary("Registrar faturamento do pedido")]
    [EndpointDescription("Registra a nota fiscal emitida externamente e gera os recebíveis conforme os prazos do pedido.")]
    [ProducesResponseType<InvoiceResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<InvoiceResponse>> Register(
        Guid saleId,
        [FromBody] RegisterInvoiceRequest request,
        CancellationToken ct)
    {
        InvoiceResponse response = await mediator.SendAsync(
            new RegisterInvoiceCommand(saleId, request.InvoiceNumber, request.BillingDate), ct);
        return CreatedAtAction(nameof(GetBySaleId), new { saleId }, response);
    }
}
