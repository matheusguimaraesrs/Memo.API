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
        RuleFor(sale => sale.Items)
            .NotEmpty().WithMessage("A venda deve possuir pelo menos um item.");
        RuleFor(sale => sale.InstallmentCount)
            .Must(count => !count.HasValue || count.Value is >= 1 and <= 12)
            .WithMessage("A quantidade de parcelas deve estar entre 1 e 12.")
            .Must((sale, count) => count.HasValue == sale.FirstDueDate.HasValue)
            .WithMessage("Informe juntos a quantidade de parcelas e o primeiro vencimento.");
        RuleFor(sale => sale.FirstDueDate)
            .Must(dueDate => !dueDate.HasValue || dueDate.Value != default)
            .WithMessage("A data do primeiro vencimento é obrigatória.");
        RuleFor(sale => sale.IsInstallmentPayment)
            .Must((sale, isInstallmentPayment) => isInstallmentPayment switch
            {
                true => sale.InstallmentCount.HasValue && sale.FirstDueDate.HasValue,
                false or null => !sale.InstallmentCount.HasValue && !sale.FirstDueDate.HasValue
            })
            .WithMessage("Informe a forma de pagamento e os dados do parcelamento corretamente.");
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
