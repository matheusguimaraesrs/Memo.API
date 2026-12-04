using FluentValidation;

namespace Memo.Application.Features.Orders.Commands;

internal abstract class OrderDataValidator<T> : AbstractValidator<T> where T : IOrderData
{
    protected OrderDataValidator()
    {
        RuleFor(order => order.CustomerId)
            .NotEmpty().WithMessage("O cliente é obrigatório.");
        RuleFor(order => order.CompanyId)
            .NotEmpty().WithMessage("A empresa é obrigatória.");
        RuleFor(order => order.SellerId)
            .NotEmpty().WithMessage("O vendedor é obrigatório.");
        RuleFor(order => order.OrderDate)
            .Must(date => date != default && date <= DateTime.UtcNow)
            .WithMessage("A data do pedido é obrigatória e não pode ser futura.");
        RuleFor(order => order.TypeSale)
            .IsInEnum().WithMessage("O tipo de venda é inválido.");
        RuleFor(order => order.InstallmentCount)
            .InclusiveBetween(1, 12).WithMessage("A quantidade de parcelas deve estar entre 1 e 12.");
        RuleFor(order => order.Items)
            .NotEmpty().WithMessage("O pedido deve possuir pelo menos um item.")
            .Must(items => items is null || items.Select(item => item.ProductId).Distinct().Count() == items.Count)
            .WithMessage("Cada produto só pode aparecer uma vez no pedido.");
        RuleForEach(order => order.Items).ChildRules(item =>
        {
            item.RuleFor(line => line.ProductId)
                .NotEmpty().WithMessage("O produto é obrigatório.");
            item.RuleFor(line => line.Quantity)
                .GreaterThan(0).WithMessage("A quantidade deve ser maior que zero.");
        });
    }
}
