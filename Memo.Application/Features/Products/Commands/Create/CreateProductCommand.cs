using Memo.Application.Common.CQRS;

namespace Memo.Application.Features.Products.Commands.Create;

public sealed record CreateProductCommand(
    string Code,
    string Line,
    string Name,
    string? Description,
    decimal WeightKg,
    Guid? CompanyId) : IRequest<Guid>;
