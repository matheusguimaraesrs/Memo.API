using FluentValidation;
using Memo.Domain.ValueObjects;

namespace Memo.Application.Features.PriceTables.Commands.Save;

internal sealed class SavePriceTableValidator : AbstractValidator<SavePriceTableCommand>
{
    public SavePriceTableValidator()
    {
        RuleFor(table => table.CompanyId)
            .NotEmpty().WithMessage("A empresa é obrigatória.");
        RuleFor(table => table.Name)
            .NotEmpty().WithMessage("O nome da tabela é obrigatório.")
            .MaximumLength(100).WithMessage("O nome da tabela deve ter no máximo 100 caracteres.");
        RuleFor(table => table.ReferenceMonth)
            .NotEmpty().WithMessage("O mês de referência é obrigatório.");
        RuleFor(table => table.TierStartsKg)
            .NotEmpty().WithMessage("Informe as faixas de peso.")
            .Must(tiers => tiers is null || tiers.Count <= PriceSchedule.MaximumTiers)
            .WithMessage($"A tabela aceita no máximo {PriceSchedule.MaximumTiers} faixas de peso.");
        RuleFor(table => table.Items)
            .NotNull().WithMessage("Informe os preços dos produtos.");
        RuleForEach(table => table.Items).ChildRules(item =>
        {
            item.RuleFor(entry => entry.ProductId)
                .NotEmpty().WithMessage("O produto é obrigatório.");
            item.RuleFor(entry => entry.TierPrices)
                .NotEmpty().WithMessage("Informe os preços por faixa.");
            item.RuleFor(entry => entry.FullLoadPrice)
                .GreaterThan(0).WithMessage("O preço de carga fechada deve ser maior que zero.");
        });
    }
}
