using Memo.Application.Common.CQRS;
using Memo.Application.Features.Notifications.Queries.GetOverdueSales;
using Memo.Application.Features.Notifications.Responses;
using Microsoft.AspNetCore.Mvc;

namespace Memo.API.Controllers;

[ApiController]
[Route("api/notifications")]
public sealed class NotificationsController(IMediator mediator) : ControllerBase
{
    [HttpGet("overdue-sales")]
    [EndpointSummary("Listar vendas inadimplentes")]
    [EndpointDescription("Retorna as vendas faturadas com parcelas vencidas e não pagas, da mais antiga para a mais recente.")]
    [ProducesResponseType<IReadOnlyList<OverdueSaleResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OverdueSaleResponse>>> GetOverdueSales(CancellationToken ct)
    {
        IReadOnlyList<OverdueSaleResponse> result =
            await mediator.SendAsync(new GetOverdueSalesQuery(), ct);
        return Ok(result);
    }
}
