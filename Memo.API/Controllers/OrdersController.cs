using Memo.Application.Common.CQRS;
using Memo.Application.Features.Orders.Commands.Cancel;
using Memo.Application.Features.Orders.Commands.Create;
using Memo.Application.Features.Orders.Commands.Update;
using Memo.Application.Features.Orders.Queries.GetAll;
using Memo.Application.Features.Orders.Queries.GetYears;
using Memo.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Memo.API.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Listar pedidos paginado")]
    [EndpointDescription("Retorna os pedidos, do mais recente ao mais antigo, com filtros opcionais por situação e data do pedido.")]
    public async Task<IActionResult> GetAllPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] OrderStatus? status = null,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null,
        CancellationToken ct = default)
    {
        var result = await mediator.SendAsync(new GetAllOrdersQuery(page, pageSize, status, from, to), ct);
        return Ok(result);
    }

    [HttpGet("years")]
    [EndpointSummary("Listar anos com pedido")]
    [EndpointDescription("Retorna os anos que têm pedido, além do vigente, do mais recente ao mais antigo.")]
    public async Task<IActionResult> GetYears(CancellationToken ct = default)
    {
        var result = await mediator.SendAsync(new GetOrderYearsQuery(), ct);
        return Ok(result);
    }

    [HttpPost]
    [EndpointSummary("Criar pedido")]
    [EndpointDescription("Cria um pedido e retorna o seu ID. Para faturar, crie uma venda informando o pedido.")]
    public async Task<IActionResult> Create([FromBody] CreateOrderCommand command, CancellationToken ct = default)
    {
        Guid id = await mediator.SendAsync(command, ct);
        return Created($"/api/orders/{id}", id);
    }

    [HttpPut("{id:guid}")]
    [EndpointSummary("Alterar pedido")]
    [EndpointDescription("Edita um pedido em aberto.")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateOrderCommand command,
        CancellationToken ct = default)
    {
        await mediator.SendAsync(command with { Id = id }, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [EndpointSummary("Cancelar pedido")]
    [EndpointDescription("Cancela um pedido em aberto.")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct = default)
    {
        await mediator.SendAsync(new CancelOrderCommand(id), ct);
        return NoContent();
    }
}
