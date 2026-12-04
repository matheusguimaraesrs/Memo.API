using FluentValidation;

namespace Memo.Application.Features.Companies.Commands.Create;

internal sealed class CreateCompanyValidator : AbstractValidator<CreateCompanyCommand>
{
    public CreateCompanyValidator()
    {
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