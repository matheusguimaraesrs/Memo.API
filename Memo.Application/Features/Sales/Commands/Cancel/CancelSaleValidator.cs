using FluentValidation;

namespace Memo.Application.Features.Sales.Commands.Cancel;

internal sealed class CancelSaleValidator : AbstractValidator<CancelSaleCommand>
{
    public CancelSaleValidator()
    {
        RuleFor(sale => sale.Id)
            .NotEmpty().WithMessage("O identificador é obrigatório.");
    }
}
