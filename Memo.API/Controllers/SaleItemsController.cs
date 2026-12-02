using Memo.Application.Common.CQRS;
using Memo.Application.Features.SaleItems.Queries.GetBySaleId;
using Microsoft.AspNetCore.Mvc;

namespace Memo.API.Controllers;

[ApiController]
[Route("api/sale-items")]
public sealed class SaleItemsController(IMediator mediator) : ControllerBase
{
    [HttpGet("sale/{saleId:guid}")]
    [EndpointSummary("Listar itens de uma venda")]
    [EndpointDescription("Retorna os itens associados a uma venda.")]
    public async Task<IActionResult> GetBySaleId(Guid saleId, CancellationToken ct = default)
    {
        var result = await mediator.SendAsync(new GetSaleItemsBySaleIdQuery(saleId), ct);
        return Ok(result);
    }
}
