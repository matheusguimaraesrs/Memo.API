using FluentValidation;

namespace Memo.Application.Features.Sales.Commands.Delete;

internal sealed class DeleteSaleValidator : AbstractValidator<DeleteSaleCommand>
{
    public DeleteSaleValidator()
    {
        RuleFor(sale => sale.Id)
            .NotEmpty().WithMessage("O identificador é obrigatório.");
    }
}
