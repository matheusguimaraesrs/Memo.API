using Memo.Application.Common.CQRS;
using Memo.Application.Features.Installments.Responses;

namespace Memo.Application.Features.Installments.Commands.MarkUnpaid;

public sealed record UnmarkInstallmentPaidCommand(Guid InstallmentId)
    : IRequest<InstallmentResponse>;
