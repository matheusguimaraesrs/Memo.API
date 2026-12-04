using Memo.Application.Common.CQRS;
using Memo.Application.Features.PriceTables.Commands.Import;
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

    [HttpPost("import")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [EndpointSummary("Importar a tabela de preços de um PDF")]
    [EndpointDescription("Lê o PDF e devolve a prévia. Com apply=true, grava os produtos e a tabela da empresa, exceto os produtos não cadastrados informados em excludedCodes.")]
    public async Task<IActionResult> Import(
        Guid companyId,
        IFormFile file,
        [FromQuery] bool apply = false,
        [FromForm] string[]? excludedCodes = null,
        CancellationToken ct = default)
    {
        using var content = new MemoryStream();
        await file.CopyToAsync(content, ct);
        var result = await mediator.SendAsync(new ImportPriceTableCommand(companyId, content.ToArray(), apply, excludedCodes), ct);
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
