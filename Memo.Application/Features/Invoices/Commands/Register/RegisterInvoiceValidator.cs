using FluentValidation;

namespace Memo.Application.Features.Invoices.Commands.Register;

internal sealed class RegisterInvoiceValidator : AbstractValidator<RegisterInvoiceCommand>
{
    public RegisterInvoiceValidator()
    {
        RuleFor(command => command.SaleId)
            .NotEmpty().WithMessage("O pedido é obrigatório.");
        RuleFor(command => command.InvoiceNumber)
            .Must(number => !string.IsNullOrWhiteSpace(number))
            .WithMessage("O número da nota fiscal é obrigatório.")
            .MaximumLength(100).WithMessage("O número da nota fiscal deve ter no máximo 100 caracteres.");
        RuleFor(command => command.BillingDate)
            .Must(date => date != default && date <= DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("A data de faturamento é obrigatória e não pode ser futura.");
    }
}
