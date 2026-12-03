using FluentValidation;
using Memo.Domain.Enums;

namespace Memo.Application.Features.Sales.Commands.Update;

internal sealed class UpdateSaleValidator : AbstractValidator<UpdateSaleCommand>
{
    public UpdateSaleValidator()
    {
        RuleFor(sale => sale.Id)
            .NotEmpty().WithMessage("O identificador é obrigatório.");
        RuleFor(sale => sale.CustomerId)
            .NotEmpty().WithMessage("O cliente é obrigatório.");
        RuleFor(sale => sale.CompanyId)
            .NotEmpty().WithMessage("A empresa é obrigatória.");
        RuleFor(sale => sale.SellerId)
            .NotEmpty().WithMessage("O vendedor é obrigatório.");
        RuleFor(sale => sale.SaleDate)
            .Must(saleDate => saleDate != default && saleDate <= DateTime.UtcNow)
            .WithMessage("A data é obrigatória e não pode ser futura.");
        RuleFor(sale => sale.TypeSale)
            .IsInEnum().WithMessage("O tipo de venda é inválido.");
        RuleFor(sale => sale.InvoiceNumber)
            .Must((sale, invoiceNumber) => sale.TypeSale == TypeSale.FREE_SAMPLE
                ? string.IsNullOrWhiteSpace(invoiceNumber)
                : !string.IsNullOrWhiteSpace(invoiceNumber) && invoiceNumber.Trim().Length <= 100)
            .WithMessage("O número da nota fiscal é obrigatório e deve ter no máximo 100 caracteres.");
        RuleFor(sale => sale.BillingDate)
            .Must((sale, billingDate) => sale.TypeSale == TypeSale.FREE_SAMPLE
                ? !billingDate.HasValue
                : billingDate.HasValue &&
                    billingDate.Value != default &&
                    billingDate.Value <= DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("A data de faturamento é obrigatória e não pode ser futura.");
        RuleFor(sale => sale.Items)
            .NotEmpty().WithMessage("A venda deve possuir pelo menos um item.");
        RuleFor(sale => sale.InstallmentCount)
            .Must(count => !count.HasValue || count.Value is >= 1 and <= 12)
            .WithMessage("A quantidade de parcelas deve estar entre 1 e 12.")
            .Must((sale, count) => sale.IsInstallmentPayment switch
            {
                true => count is >= 2,
                false => !count.HasValue || count == 1,
                null => true
            })
            .WithMessage("O parcelamento deve ter entre 2 e 12 parcelas.");
        RuleFor(sale => sale.FirstInstallmentDueDate)
            .Must((sale, dueDate) =>
            {
                bool isInstallmentPayment = sale.IsInstallmentPayment ??
                    sale.InstallmentCount.GetValueOrDefault(1) > 1;
                return sale.TypeSale != TypeSale.SALE ||
                    (isInstallmentPayment
                        ? dueDate.HasValue &&
                            sale.BillingDate.HasValue &&
                            dueDate.Value >= sale.BillingDate.Value
                        : !dueDate.HasValue);
            })
            .WithMessage("A data da primeira parcela não pode ser anterior à data de faturamento.");
        RuleFor(sale => sale.InstallmentIntervalDays)
            .Must(days => !days.HasValue || days.Value >= 0)
            .WithMessage("O intervalo entre parcelas não pode ser negativo.");
        RuleFor(sale => sale.CashDueDate)
            .Must((sale, date) =>
            {
                bool isInstallmentPayment = sale.IsInstallmentPayment ??
                    sale.InstallmentCount.GetValueOrDefault(1) > 1;
                return sale.TypeSale != TypeSale.SALE ||
                    isInstallmentPayment ||
                    (date.HasValue &&
                        sale.BillingDate.HasValue &&
                        date.Value >= sale.BillingDate.Value);
            })
            .WithMessage("A data do pagamento não pode ser anterior à data de faturamento.");
        RuleFor(sale => sale.IsInstallmentPayment)
            .Must((sale, isInstallmentPayment) => isInstallmentPayment switch
            {
                true => sale.InstallmentCount.HasValue &&
                    sale.FirstInstallmentDueDate.HasValue &&
                    sale.InstallmentIntervalDays is > 0 &&
                    !sale.CashDueDate.HasValue,
                false => (sale.InstallmentCount is null or 1) &&
                    (sale.InstallmentIntervalDays is null or 0),
                null => true
            })
            .WithMessage("Informe a forma de pagamento e os dados do parcelamento corretamente.");
        RuleFor(sale => sale)
            .Must(sale => sale.InstallmentCount switch
            {
                null or 1 => sale.InstallmentIntervalDays is null or 0,
                > 1 => sale.FirstInstallmentDueDate.HasValue &&
                    sale.InstallmentIntervalDays is > 0 &&
                    !sale.CashDueDate.HasValue,
                _ => true
            })
            .WithMessage("Informe os prazos do plano de pagamento corretamente.");
        RuleFor(sale => sale.TypeSale)
            .NotEqual(TypeSale.FREE_SAMPLE)
            .WithMessage("Não é possível parcelar uma amostra grátis.")
            .When(sale => sale.IsInstallmentPayment == true);
        RuleForEach(sale => sale.Items).ChildRules(item =>
        {
            item.RuleFor(saleItem => saleItem.ProductId)
                .NotEmpty().WithMessage("O produto é obrigatório.");
            item.RuleFor(saleItem => saleItem.Quantity)
                .GreaterThan(0).WithMessage("A quantidade deve ser maior que zero.");
        });
    }
}
