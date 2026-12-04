using FluentValidation;

namespace Memo.Application.Features.Dashboard.Commands.SaveSalesGoals;

internal sealed class SaveSalesGoalsValidator : AbstractValidator<SaveSalesGoalsCommand>
{
    public SaveSalesGoalsValidator()
    {
        RuleFor(command => command.Year)
            .InclusiveBetween(2000, 2100).WithMessage("O ano da meta é inválido.");

        RuleFor(command => command.MonthlyAmount)
            .InclusiveBetween(0m, 999_999_999m).WithMessage("O valor da meta é inválido.");
    }
}
