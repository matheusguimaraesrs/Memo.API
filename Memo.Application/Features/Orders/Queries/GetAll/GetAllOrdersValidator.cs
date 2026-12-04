using FluentValidation;

namespace Memo.Application.Features.Orders.Queries.GetAll;

internal sealed class GetAllOrdersValidator : AbstractValidator<GetAllOrdersQuery>
{
    public GetAllOrdersValidator()
    {
        RuleFor(query => query.Page)
            .GreaterThan(0).WithMessage("O número da página deve ser maior que zero.");
        RuleFor(query => query.PageSize)
            .InclusiveBetween(10, 100).WithMessage("A quantidade por página deve estar entre 10 e 100.");
        RuleFor(query => query.Status)
            .IsInEnum().WithMessage("A situação do pedido é inválida.");

        RuleFor(query => query.To)
            .GreaterThanOrEqualTo(query => query.From)
            .When(query => query.From.HasValue && query.To.HasValue)
            .WithMessage("A data final não pode ser anterior à inicial.");
    }
}
