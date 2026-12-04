using Memo.Domain.Entities;

namespace Memo.Application.Features.Products.Responses;

public sealed record ProductResponse(
    Guid Id,
    string Code,
    string Line,
    string Name,
    string? Description,
    decimal WeightKg,
    Guid CompanyId)
{
    internal static ProductResponse From(Product product) => new(
        product.Id,
        product.Code,
        product.Line,
        product.Name,
        product.Description,
        product.WeightKg,
        product.CompanyId);
}
