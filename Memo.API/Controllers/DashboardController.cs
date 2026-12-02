using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Queries.GetSalesCashFlow;
using Memo.Application.Features.Dashboard.Responses;
using Microsoft.AspNetCore.Mvc;

namespace Memo.API.Controllers;

[ApiController]
[Route("api/dashboard")]
public sealed class DashboardController(IMediator mediator) : ControllerBase
{
    [HttpGet("sales-cash-flow")]
    [EndpointSummary("Obter dados de vendas pagas e em aberto")]
    [EndpointDescription("Retorna as parcelas das vendas faturadas, incluindo vencimento e estado de pagamento.")]
    [ProducesResponseType<IReadOnlyList<SaleCashFlowEntryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SaleCashFlowEntryResponse>>> GetSalesCashFlow(
        CancellationToken ct)
    {
        IReadOnlyList<SaleCashFlowEntryResponse> result =
            await mediator.SendAsync(new GetSalesCashFlowQuery(), ct);
        return Ok(result);
    }
}
