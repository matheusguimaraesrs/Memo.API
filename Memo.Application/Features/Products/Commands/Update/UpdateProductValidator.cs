using FluentValidation;

namespace Memo.Application.Features.Products.Commands.Update;

internal sealed class UpdateProductValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductValidator()
    {
        RuleFor(product => product.Id)
            .NotEmpty().WithMessage("O identificador é obrigatório.");
        RuleFor(product => product.Name)
            .NotEmpty().WithMessage("Nome é obrigatório.")
            .MaximumLength(100).WithMessage("Nome deve ter no máximo 100 caracteres.");
        RuleFor(product => product.Description)
            .MaximumLength(255).WithMessage("A descrição deve ter no máximo 255 caracteres.");
        RuleFor(product => product.UnitPrice)
            .NotEmpty().WithMessage("O preço é obrigatório.")
            .GreaterThan(0).WithMessage("O preço deve ser maior que zero.");
        RuleFor(product => product.CompanyId)
            .Must(companyId => companyId.HasValue && companyId.Value != Guid.Empty)
            .WithMessage("A empresa é obrigatória.");
    }
}