using FluentValidation;

namespace Memo.Application.Features.Products.Commands.Update;

internal sealed class UpdateProductValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductValidator()
    {
        RuleFor(product => product.Id)
            .NotEmpty().WithMessage("O identificador é obrigatório.");
        RuleFor(product => product.Code)
            .NotEmpty().WithMessage("O código é obrigatório.")
            .MaximumLength(20).WithMessage("O código deve ter no máximo 20 caracteres.");
        RuleFor(product => product.Line)
            .NotEmpty().WithMessage("A linha é obrigatória.")
            .MaximumLength(50).WithMessage("A linha deve ter no máximo 50 caracteres.");
        RuleFor(product => product.Name)
            .NotEmpty().WithMessage("Nome é obrigatório.")
            .MaximumLength(150).WithMessage("Nome deve ter no máximo 150 caracteres.");
        RuleFor(product => product.Description)
            .MaximumLength(255).WithMessage("A descrição deve ter no máximo 255 caracteres.");
        RuleFor(product => product.WeightKg)
            .GreaterThan(0).WithMessage("O peso deve ser maior que zero.")
            .LessThanOrEqualTo(100_000).WithMessage("O peso informado é alto demais.")
            .PrecisionScale(10, 3, true).WithMessage("O peso deve ter no máximo 3 casas decimais.");
        RuleFor(product => product.CompanyId)
            .Must(companyId => companyId.HasValue && companyId.Value != Guid.Empty)
            .WithMessage("A empresa é obrigatória.");
    }
}
