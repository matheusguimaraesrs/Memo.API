using FluentValidation;

namespace Memo.Application.Features.Dashboard.Queries.GetSellerPerformance;

internal sealed class GetSellerPerformanceValidator : AbstractValidator<GetSellerPerformanceQuery>
{
    public GetSellerPerformanceValidator()
    {
        RuleFor(query => query.Year)
            .InclusiveBetween(2000, 2100).WithMessage("Ano inválido.");

        RuleFor(query => query.Month)
            .InclusiveBetween(1, 12).WithMessage("O mês deve estar entre 1 e 12.");
    }
}
