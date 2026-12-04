using Memo.Application.Common.CQRS;
using Memo.Application.Features.PriceTables.Commands.Save;
using Memo.Application.Features.PriceTables.Queries.GetByCompany;
using Microsoft.AspNetCore.Mvc;

namespace Memo.API.Controllers;

[ApiController]
[Route("api/companies/{companyId:guid}/price-table")]
public sealed class PriceTablesController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Buscar a tabela de preços da empresa")]
    [EndpointDescription("Retorna as faixas de peso e os preços por produto da empresa.")]
    public async Task<IActionResult> Get(Guid companyId, CancellationToken ct = default)
    {
        var result = await mediator.SendAsync(new GetPriceTableByCompanyQuery(companyId), ct);
        return Ok(result);
    }

    [HttpPut]
    [EndpointSummary("Salvar a tabela de preços da empresa")]
    [EndpointDescription("Cria ou substitui a tabela de preços. Vendas já registradas não são alteradas.")]
    public async Task<IActionResult> Save(
        Guid companyId,
        [FromBody] SavePriceTableCommand command,
        CancellationToken ct = default)
    {
        await mediator.SendAsync(command with { CompanyId = companyId }, ct);
        return NoContent();
    }
}
