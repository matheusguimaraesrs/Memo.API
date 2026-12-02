using Memo.Application.Common.CQRS;
using Memo.Application.Features.Installments.Responses;

namespace Memo.Application.Features.Installments.Commands.MarkPaid;

public sealed record MarkInstallmentPaidCommand(Guid InstallmentId)
    : IRequest<InstallmentResponse>;
