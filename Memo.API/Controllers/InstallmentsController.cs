using Memo.Application.Common.CQRS;
using Memo.Application.Features.Installments.Commands.CreatePlan;
using Memo.Application.Features.Installments.Commands.DeletePlan;
using Memo.Application.Features.Installments.Commands.MarkPaid;
using Memo.Application.Features.Installments.Commands.MarkUnpaid;
using Memo.Application.Features.Installments.Queries.GetBySaleId;
using Memo.API.Contracts.Installments;
using Microsoft.AspNetCore.Mvc;

namespace Memo.API.Controllers;

[ApiController]
[Route("api/installments")]
public sealed class InstallmentsController(IMediator mediator) : ControllerBase
{
    [HttpGet("sale/{saleId:guid}")]
    [EndpointSummary("Listar parcelas de uma venda")]
    [EndpointDescription("Retorna as parcelas ordenadas pelo número da parcela.")]
    public async Task<IActionResult> GetBySaleId(Guid saleId, CancellationToken ct = default)
    {
        var result = await mediator.SendAsync(new GetInstallmentsBySaleIdQuery(saleId), ct);
        return Ok(result);
    }

    [HttpPost("sale/{saleId:guid}")]
    [EndpointSummary("Configurar condições de pagamento")]
    [EndpointDescription("Atualiza os prazos do pedido; os recebíveis são gerados no faturamento.")]
    public async Task<IActionResult> CreatePlan(
        Guid saleId,
        [FromBody] CreateInstallmentPlanRequest request,
        CancellationToken ct = default)
    {
        var command = new CreateInstallmentPlanCommand(
            saleId,
            request.InstallmentCount,
            request.FirstInstallmentDueDate,
            request.InstallmentIntervalDays,
            request.CashDueDate);
        var result = await mediator.SendAsync(command, ct);
        return Ok(result);
    }

    [HttpDelete("sale/{saleId:guid}")]
    [EndpointSummary("Remover plano de parcelas")]
    [EndpointDescription("Remove o plano quando nenhuma parcela foi paga e define uma data futura para pagamento à vista.")]
    public async Task<IActionResult> DeletePlan(
        Guid saleId,
        [FromQuery] DateOnly cashDueDate,
        CancellationToken ct = default)
    {
        await mediator.SendAsync(new DeleteInstallmentPlanCommand(saleId, cashDueDate), ct);
        return NoContent();
    }

    [HttpPatch("{installmentId:guid}/paid")]
    [EndpointSummary("Marcar parcela como paga")]
    [EndpointDescription("Registra a quitação integral da parcela na data atual.")]
    public async Task<IActionResult> MarkAsPaid(Guid installmentId, CancellationToken ct = default)
    {
        var result = await mediator.SendAsync(new MarkInstallmentPaidCommand(installmentId), ct);
        return Ok(result);
    }

    [HttpPatch("{installmentId:guid}/unpaid")]
    [EndpointSummary("Desmarcar parcela como paga")]
    [EndpointDescription("Reverte o registro de pagamento de uma parcela.")]
    public async Task<IActionResult> MarkAsUnpaid(Guid installmentId, CancellationToken ct = default)
    {
        var result = await mediator.SendAsync(new UnmarkInstallmentPaidCommand(installmentId), ct);
        return Ok(result);
    }
}
