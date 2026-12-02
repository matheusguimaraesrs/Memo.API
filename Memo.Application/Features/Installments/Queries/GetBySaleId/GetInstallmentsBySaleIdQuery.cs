using Memo.Application.Common.CQRS;
using Memo.Application.Features.Installments.Responses;

namespace Memo.Application.Features.Installments.Queries.GetBySaleId;

public sealed record GetInstallmentsBySaleIdQuery(Guid SaleId)
    : IRequest<IReadOnlyList<InstallmentResponse>>;
