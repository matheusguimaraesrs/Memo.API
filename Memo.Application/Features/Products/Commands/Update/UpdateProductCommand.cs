using Memo.Application.Common.CQRS;

namespace Memo.Application.Features.Products.Commands.Update;

public sealed record UpdateProductCommand(
    Guid Id,
    string Code,
    string Line,
    string Name,
    string? Description,
    decimal WeightKg,
    Guid? CompanyId) : IRequest<Guid>;
