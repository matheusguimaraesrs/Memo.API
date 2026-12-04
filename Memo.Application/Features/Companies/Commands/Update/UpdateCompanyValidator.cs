using FluentValidation;

namespace Memo.Application.Features.Companies.Commands.Update;

internal sealed class UpdateCompanyValidator : AbstractValidator<UpdateCompanyCommand>
{
    public UpdateCompanyValidator()
    {
        RuleFor(company => company.Id)
            .NotEmpty().WithMessage("O identificador é obrigatório.");
        
        RuleFor(company => company.Name)
            .NotEmpty().WithMessage("Nome é obrigatório.")
            .MaximumLength(100).WithMessage("Nome deve ter no máximo 100 caracteres.");
        
        RuleFor(company => company.CommissionPercentage)
            .NotNull().WithMessage("Comissão é obrigatória.");

        RuleFor(company => company.CommissionPercentage)
            .Must(commission => commission is > 0m and <= 100m)
            .When(company => company.CommissionPercentage.HasValue)
            .WithMessage("A comissão deve ser maior que 0% e no máximo 100%.");
    }
}