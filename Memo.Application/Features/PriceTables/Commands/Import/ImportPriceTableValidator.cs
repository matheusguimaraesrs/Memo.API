using FluentValidation;

namespace Memo.Application.Features.PriceTables.Commands.Import;

internal sealed class ImportPriceTableValidator : AbstractValidator<ImportPriceTableCommand>
{
    public const int MaximumBytes = 5 * 1024 * 1024;

    public ImportPriceTableValidator()
    {
        RuleFor(command => command.CompanyId)
            .NotEmpty().WithMessage("A empresa é obrigatória.");
        RuleFor(command => command.Content)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Selecione um arquivo PDF.")
            .Must(content => content.Length <= MaximumBytes).WithMessage("O arquivo deve ter no máximo 5 MB.")
            .Must(content => content.AsSpan().StartsWith("%PDF"u8)).WithMessage("O arquivo deve ser um PDF.");
    }
}
