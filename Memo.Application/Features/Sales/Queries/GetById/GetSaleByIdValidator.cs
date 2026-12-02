using FluentValidation;

namespace Memo.Application.Features.Sales.Queries.GetById;

internal sealed class GetSaleByIdValidator : AbstractValidator<GetSaleByIdQuery>
{
    public GetSaleByIdValidator()
    {
        RuleFor(query => query.Id)
            .NotEmpty().WithMessage("O identificador é obrigatório.");
    }
}
