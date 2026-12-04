using FluentValidation;

namespace Memo.Application.Features.Products.Queries.GetAll;

internal sealed class GetAllProductsValidator : AbstractValidator<GetAllProductsQuery>
{
    public GetAllProductsValidator()
    {
        RuleFor(query => query.Page)
            .GreaterThan(0).WithMessage("O número da página deve ser maior que zero.");
        
        RuleFor(query => query.PageSize)
            .InclusiveBetween(10, 100).WithMessage("A quantidade por página deve estar entre 10 e 100.");

        RuleFor(query => query.Search)
            .MaximumLength(100).WithMessage("A pesquisa deve ter no máximo 100 caracteres.");

        RuleFor(query => query.Line)
            .MaximumLength(50).WithMessage("A linha deve ter no máximo 50 caracteres.");
    }
}