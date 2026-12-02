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
        RuleForEach(sale => sale.Items).ChildRules(item =>
        {
            item.RuleFor(saleItem => saleItem.ProductId)
                .NotEmpty().WithMessage("O produto é obrigatório.");
            item.RuleFor(saleItem => saleItem.Quantity)
                .GreaterThan(0).WithMessage("A quantidade deve ser maior que zero.");
        });
    }
}
