using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Queries.GetSalesCashFlow;
using Memo.Application.Features.Dashboard.Queries.GetSalesPerformance;
using Memo.Application.Features.Dashboard.Queries.GetSalesRankings;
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

    [HttpGet("sales-performance")]
    [EndpointSummary("Obter desempenho de vendas do ano")]
    [EndpointDescription("Retorna a receita recebida (parcelas pagas) e os pedidos do ano até hoje e do mesmo período do ano anterior.")]
    [ProducesResponseType<SalesPerformanceResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SalesPerformanceResponse>> GetSalesPerformance(CancellationToken ct)
    {
        SalesPerformanceResponse result = await mediator.SendAsync(new GetSalesPerformanceQuery(), ct);
        return Ok(result);
    }

    [HttpGet("sales-rankings")]
    [EndpointSummary("Obter rankings de vendas do ano")]
    [EndpointDescription("Retorna as vendas faturadas no ano corrente por empresa, cliente e produto.")]
    [ProducesResponseType<SalesRankingsResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SalesRankingsResponse>> GetSalesRankings(CancellationToken ct)
    {
        SalesRankingsResponse result = await mediator.SendAsync(new GetSalesRankingsQuery(), ct);
        return Ok(result);
    }
}
