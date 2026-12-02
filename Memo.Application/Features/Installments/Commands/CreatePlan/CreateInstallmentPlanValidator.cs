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
        RuleFor(command => command.FirstInstallmentDueDate)
            .Must((command, dueDate) => command.InstallmentCount == 1
                ? !dueDate.HasValue
                : dueDate.HasValue &&
                    dueDate.Value > DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("A data da primeira parcela deve ser futura.");
        RuleFor(command => command.InstallmentIntervalDays)
            .Must((command, days) => command.InstallmentCount == 1 ? days == 0 : days > 0)
            .WithMessage("Informe um intervalo positivo para parcelas ou zero para pagamento à vista.");
        RuleFor(command => command.CashDueDate)
            .Must(date => !date.HasValue ||
                date.Value > DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("A data do pagamento à vista deve ser futura.");
    }
}
