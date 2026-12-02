using FluentValidation;

namespace Memo.Application.Features.Products.Commands.Delete;

internal sealed class DeleteProductValidator : AbstractValidator<DeleteProductCommand>
{
    public DeleteProductValidator()
    {
        RuleFor(product => product.Id)
            .NotEmpty().WithMessage("O identificador é obrigatório.");
    }
}