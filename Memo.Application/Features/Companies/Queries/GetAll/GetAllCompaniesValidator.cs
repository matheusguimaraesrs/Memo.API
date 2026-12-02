using FluentValidation;

namespace Memo.Application.Features.Companies.Queries.GetAll;

internal sealed class GetAllCompaniesValidator : AbstractValidator<GetAllCompaniesQuery>
{
    public GetAllCompaniesValidator()
    {
        RuleFor(query => query.Page)
            .GreaterThan(0).WithMessage("O número da página deve ser maior que zero.");
        
        RuleFor(query => query.PageSize)
            .InclusiveBetween(10, 100).WithMessage("A quantidade por página deve estar entre 10 e 100.");
    }
}