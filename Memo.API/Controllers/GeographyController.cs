using Memo.Application.Common.CQRS;
using Memo.Application.Features.Geography.Commands.ImportMaps;
using Memo.Application.Features.Geography.Queries.GetMap;
using Memo.Application.Features.Geography.Responses;
using Microsoft.AspNetCore.Mvc;

namespace Memo.API.Controllers;

[ApiController]
[Route("api/geography")]
public sealed class GeographyController(IMediator mediator) : ControllerBase
{
    [HttpGet("maps/{code}")]
    [EndpointSummary("Obter um mapa")]
    [EndpointDescription("Retorna o mapa do estado (código de 2 dígitos) ou de um município (7 dígitos), pelo código do IBGE.")]
    [ProducesResponseType<MapResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MapResponse>> GetMap(string code, CancellationToken ct)
    {
        MapResponse result = await mediator.SendAsync(new GetMapQuery(code), ct);
        return Ok(result);
    }

    [HttpPost("maps/import")]
    [EndpointSummary("Importar mapas do IBGE")]
    [EndpointDescription("Baixa do IBGE os municípios do Rio de Janeiro e seus bairros e grava os mapas no banco.")]
    [ProducesResponseType<ImportMapsResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ImportMapsResponse>> ImportMaps(CancellationToken ct)
    {
        ImportMapsResponse result = await mediator.SendAsync(new ImportMapsCommand(), ct);
        return Ok(result);
    }
}
