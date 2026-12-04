using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Commands.SaveSalesGoals;
using Memo.Application.Features.Dashboard.Queries.GetCustomerLocations;
using Memo.Application.Features.Dashboard.Queries.GetMonthlySales;
using Memo.Application.Features.Dashboard.Queries.GetSalesCashFlow;
using Memo.Application.Features.Dashboard.Queries.GetSalesGoals;
using Memo.Application.Features.Dashboard.Queries.GetSalesPerformance;
using Memo.Application.Features.Dashboard.Queries.GetSalesRankings;
using Memo.Application.Features.Dashboard.Queries.GetSellerPerformance;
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

    [HttpGet("customer-locations")]
    [EndpointSummary("Obter localização dos clientes")]
    [EndpointDescription("Retorna a quantidade de clientes por estado, cidade e bairro.")]
    [ProducesResponseType<IReadOnlyList<CustomerLocationResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CustomerLocationResponse>>> GetCustomerLocations(CancellationToken ct)
    {
        IReadOnlyList<CustomerLocationResponse> result = await mediator.SendAsync(new GetCustomerLocationsQuery(), ct);
        return Ok(result);
    }

    [HttpGet("sales-performance")]
    [EndpointSummary("Obter desempenho de vendas do ano")]
    [EndpointDescription("Retorna a comissão recebida (sobre parcelas pagas) e os pedidos do ano até hoje e do mesmo período do ano anterior.")]
    [ProducesResponseType<SalesPerformanceResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SalesPerformanceResponse>> GetSalesPerformance(CancellationToken ct)
    {
        SalesPerformanceResponse result = await mediator.SendAsync(new GetSalesPerformanceQuery(), ct);
        return Ok(result);
    }

    [HttpGet("seller-performance")]
    [EndpointSummary("Obter desempenho por vendedor")]
    [EndpointDescription("Retorna comissão recebida, vendas faturadas e pedidos de cada vendedor no ano ou no mês informado.")]
    [ProducesResponseType<SellerPerformanceResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SellerPerformanceResponse>> GetSellerPerformance(
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken ct)
    {
        SellerPerformanceResponse result = await mediator.SendAsync(new GetSellerPerformanceQuery(year, month), ct);
        return Ok(result);
    }

    [HttpGet("monthly-sales")]
    [EndpointSummary("Obter movimento mensal do ano")]
    [EndpointDescription("Retorna pedidos, faturados, pagos e cancelados de cada mês, em quantidade e valor.")]
    [ProducesResponseType<MonthlySalesResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MonthlySalesResponse>> GetMonthlySales(CancellationToken ct)
    {
        MonthlySalesResponse result = await mediator.SendAsync(new GetMonthlySalesQuery(), ct);
        return Ok(result);
    }

    [HttpGet("sales-goals")]
    [EndpointSummary("Obter metas do ano")]
    [EndpointDescription("Retorna a meta mensal e a anual do ano corrente e a comissão recebida no mês e no ano.")]
    [ProducesResponseType<SalesGoalsResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SalesGoalsResponse>> GetSalesGoals(CancellationToken ct)
    {
        SalesGoalsResponse result = await mediator.SendAsync(new GetSalesGoalsQuery(), ct);
        return Ok(result);
    }

    [HttpPut("sales-goals")]
    [EndpointSummary("Definir meta mensal")]
    [EndpointDescription("Grava a meta mensal de um ano; a anual equivale a doze meses.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SaveSalesGoals([FromBody] SaveSalesGoalsCommand command, CancellationToken ct)
    {
        await mediator.SendAsync(command, ct);
        return NoContent();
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
