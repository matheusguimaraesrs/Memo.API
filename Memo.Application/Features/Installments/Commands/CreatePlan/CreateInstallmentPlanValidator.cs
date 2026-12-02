using FluentValidation;

namespace Memo.Application.Features.Installments.Commands.CreatePlan;

internal sealed class CreateInstallmentPlanValidator : AbstractValidator<CreateInstallmentPlanCommand>
{
    public CreateInstallmentPlanValidator()
    {
        RuleFor(command => command.SaleId)
            .NotEmpty().WithMessage("A venda é obrigatória.");
        RuleFor(command => command.InstallmentCount)
            .InclusiveBetween(1, 12)
            .WithMessage("A quantidade de parcelas deve estar entre 1 e 12.");
        RuleFor(command => command.FirstInstallmentDaysAfterBilling)
            .GreaterThanOrEqualTo(0)
            .WithMessage("O prazo do primeiro vencimento não pode ser negativo.");
        RuleFor(command => command.InstallmentIntervalDays)
            .Must((command, days) => command.InstallmentCount == 1 ? days == 0 : days > 0)
            .WithMessage("Informe um intervalo positivo para parcelas ou zero para pagamento à vista.");
    }
}
