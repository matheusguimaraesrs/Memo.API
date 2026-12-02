using FluentValidation;

namespace Memo.Application.Features.Installments.Commands.CreatePlan;

internal sealed class CreateInstallmentPlanValidator : AbstractValidator<CreateInstallmentPlanCommand>
{
    public CreateInstallmentPlanValidator()
    {
        RuleFor(command => command.SaleId)
            .NotEmpty().WithMessage("A venda é obrigatória.");
        RuleFor(command => command.InstallmentCount)
            .InclusiveBetween(1, 120)
            .WithMessage("A quantidade de parcelas deve estar entre 1 e 120.");
        RuleFor(command => command.FirstDueDate)
            .Must(dueDate => dueDate != default)
            .WithMessage("A data do primeiro vencimento é obrigatória.");
    }
}
