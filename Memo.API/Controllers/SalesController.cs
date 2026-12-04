using Memo.Application.Common.CQRS;
using Memo.Application.Features.Sales.Commands.Cancel;
using Memo.Application.Features.Sales.Commands.Create;
using Memo.Application.Features.Sales.Commands.Delete;
using Memo.Application.Features.Sales.Commands.Update;
using Memo.Application.Features.Sales.Queries.GetAll;
using Memo.Application.Features.Sales.Queries.GetYears;
using Memo.Application.Features.Sales.Queries.GetById;
using Microsoft.AspNetCore.Mvc;

namespace Memo.API.Controllers;

[ApiController]
[Route("api/sales")]
public sealed class SalesController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Listar vendas paginado")]
    [EndpointDescription("Retorna uma lista paginada de vendas, com filtro opcional pela data da venda.")]
    public async Task<IActionResult> GetAllPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null,
        CancellationToken ct = default)
    {
        var result = await mediator.SendAsync(new GetAllSalesQuery(page, pageSize, from, to), ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Buscar venda por ID")]
    [EndpointDescription("Retorna os dados de uma venda específica.")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct = default)
    {
        var result = await mediator.SendAsync(new GetSaleByIdQuery(id), ct);
        return Ok(result);
    }

    [HttpGet("years")]
    [EndpointSummary("Listar anos com venda")]
    [EndpointDescription("Retorna os anos que têm venda, além do vigente, do mais recente ao mais antigo.")]
    public async Task<IActionResult> GetYears(CancellationToken ct = default)
    {
        var result = await mediator.SendAsync(new GetSaleYearsQuery(), ct);
        return Ok(result);
    }

    [HttpPost]
    [EndpointSummary("Criar venda")]
    [EndpointDescription("Cria uma venda e retorna o seu ID.")]
    public async Task<IActionResult> Create(
        [FromBody] CreateSaleCommand command,
        CancellationToken ct = default)
    {
        Guid id = await mediator.SendAsync(command, ct);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpPut("{id:guid}")]
    [EndpointSummary("Alterar venda")]
    [EndpointDescription("Edita os dados de uma venda específica.")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateSaleCommand command,
        CancellationToken ct = default)
    {
        await mediator.SendAsync(command with { Id = id }, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [EndpointSummary("Cancelar venda")]
    [EndpointDescription("Cancela uma venda sem parcelas pagas, anulando as parcelas e o pedido de origem.")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct = default)
    {
        await mediator.SendAsync(new CancelSaleCommand(id), ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Deletar venda")]
    [EndpointDescription("Exclui logicamente uma venda específica.")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct = default)
    {
        await mediator.SendAsync(new DeleteSaleCommand(id), ct);
        return NoContent();
    }
}
