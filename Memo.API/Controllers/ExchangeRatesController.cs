using Memo.Application.Common.CQRS;
using Memo.Application.Features.ExchangeRates.Queries.GetDollarQuote;
using Memo.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace Memo.API.Controllers;

[ApiController]
[Route("api/exchange-rates")]
public sealed class ExchangeRatesController(IMediator mediator) : ControllerBase
{
    [HttpGet("usd-brl")]
    [EndpointSummary("Obter cotação do dólar")]
    [EndpointDescription("Retorna a cotação comercial USD/BRL obtida da AwesomeAPI.")]
    [ProducesResponseType<DollarQuote>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<DollarQuote>> GetDollarQuote(CancellationToken ct)
    {
        DollarQuote result = await mediator.SendAsync(new GetDollarQuoteQuery(), ct);
        return Ok(result);
    }
}
